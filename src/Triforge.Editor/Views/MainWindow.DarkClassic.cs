using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal readonly ComboBox DarkCollection=Options("Classic · original game","Extended · custom biomes");
        private bool? _classicOverride;
        internal bool ClassicDark=>_classicOverride??DarkCollection.SelectedIndex==0;
        private bool _darkSwatchesReady;

        private void ConfigureDarkCollection()
        {
            ToolTip.SetTip(DarkCollection,"Classic uses the original game's Dark World art. Extended keeps custom crystals, spectral flowers, mushrooms and lava. Saved artwork is unchanged until you apply a preview.");
            DarkCollection.SelectionChanged+=(_,_)=>{
                _shadowArt.Clear();_groveImages.Clear();
                _landKey=null;_landLayer=null;_finishedLayer=null;
                _darkSwatchesReady=false;InstallDarkSwatches();UpdateSky();
                if(Studio){if(Sliders.Count>0)Defaults();}
                else if(_levels[0]!=null){Settings();Refresh();}
            };
            InstallDarkSwatches();
        }

        private string DarkLabel(string name)
        {
            if(!ClassicDark)return name;
            return name switch {
                "Dark World · Crystal fen"=>"Dark World · dark field",
                "Volcanic badlands"=>"Dark World · wasteland",
                "Dark World · crystal shale"=>"Dark World · field grass",
                "Volcanic · basalt"=>"Dark World · mountain earth",
                "Crystal growth"=>"Dark World · native trees",
                "Magenta spring"=>"Dark World · water",
                "Pink spectral flowers"=>"Dark World · native flowers",
                "Blue spectral flowers"=>"Dark World · native grass",
                "Crystal seams"=>"Dark World · native boulders",
                "Giant mushrooms"=>"Dark World · native shrubs",
                "Veined stones"=>"Dark World · native stones",
                "Jewel bushes"=>"Dark World · native bushes",
                "Lava pool"=>"Dark World · water",
                _=>name};
        }

        private void InstallDarkSwatches()
        {
            if(_darkSwatchesReady)return;
            _darkSwatchesReady=_regionTiles!=null;
            foreach(var picker in new[]{Climate,RegionPicker,Species,GrovePicker})
                picker.ItemTemplate=new FuncDataTemplate<string>((name,_)=>{
                    var label=new TextBlock{Text=DarkLabel(name),VerticalAlignment=VerticalAlignment.Center};
                    int index=picker.Items.Cast<string>().ToList().IndexOf(name);
                    int kind=picker==RegionPicker?index:picker==GrovePicker?index-1:index;
                    if(_regionTiles==null || picker==Species && index<19 || picker!=Species && kind<(picker==RegionPicker?10:8))return label;
                    bool species=picker==Species;
                    if(species && index is >=27 and <=32)return label;
                    if(species && !ClassicDark && index is 20 or 23)return label;
                    uint[] pixels;
                    int w=16,h=16;
                    if(species && index==19 && ClassicDark){pixels=DarkTreePicture();w=64;h=80;}
                    else if(species && index==19){pixels=Formation(2,0);w=h=32;}
                    else if(species && index==23){pixels=ClassicBoulder(2);w=h=32;}
                    else if(species && index==24 && !ClassicDark){pixels=Mushroom(3,0);w=h=48;}
                    else if(species)pixels=index switch {
                        20=>_regionTiles[87],21 or 22=>SpectralFlower(index,0),
                        25=>ClassicDark?ClassicProp(1):FenProp(Flint,0),
                        _=>ClassicDark?ClassicProp(0):FenProp(Bramble,0)};
                    else pixels=ShadowFloor(picker==RegionPicker?Math.Clamp(kind,10,15):kind switch {8=>10,9=>11,10=>12,12=>15,_=>14},0);
                    var pic=new Picture(w,h);
                    for(int y=0;y<h/16;y++)for(int x=0;x<w/16;x++)
                    {
                        var tile=new uint[256];
                        for(int j=0;j<16;j++)Array.Copy(pixels,(y*16+j)*w+x*16,tile,j*16,16);
                        GameEngine.Blit(pic,tile,x*16,y*16);
                    }
                    var image=new Image{Source=Bitmaps.From(pic),Width=25,Height=28,Stretch=Stretch.Uniform};
                    return Row(image,label);
                });
        }

        // Native palette index zero supplies true alpha. Some map16 pieces also
        // contain explicit ground ink. Remove only the ground connected to the
        // outside of the complete 4x5 stamp: root highlights enclosed by the
        // native outlines must survive, even when they share a ground color.
        internal static void ExtractDarkTree(uint[][] tiles)
        {
            var pixels=new uint[64*80];
            for(int t=0;t<20;t++)for(int y=0;y<16;y++)
                Array.Copy(tiles[28+t],y*16,pixels,(t/4*16+y)*64+t%4*16,16);
            RemoveExteriorGround(pixels,64,80,tiles[15].ToHashSet());
            for(int t=0;t<20;t++)
            {
                var tile=new uint[256];
                for(int y=0;y<16;y++)Array.Copy(pixels,(t/4*16+y)*64+t%4*16,tile,y*16,16);
                tiles[28+t]=tile;
            }
        }

        private static void RemoveExteriorGround(uint[] pixels,int width,int height,HashSet<uint> ground)
        {
            var seen=new bool[pixels.Length];var queue=new Queue<int>();
            void Add(int x,int y)
            {
                if((uint)x>=width || (uint)y>=height)return;
                int at=y*width+x;
                if(seen[at] || pixels[at]!=0 && !ground.Contains(pixels[at]))return;
                seen[at]=true;queue.Enqueue(at);
            }
            for(int x=0;x<width;x++){Add(x,0);Add(x,height-1);}
            for(int y=0;y<height;y++){Add(0,y);Add(width-1,y);}
            while(queue.TryDequeue(out int at))
            {
                pixels[at]=0;int x=at%width,y=at/width;
                Add(x-1,y);Add(x+1,y);Add(x,y-1);Add(x,y+1);
            }
        }

        private uint DarkTreeInk(uint c,int variant=0)=>c==0?0:ClassicDark?c:
            Tint(c,Gem(variant%2==0?0x201840u:0x402048u),22);

        internal uint[] DarkTreePicture()
        {
            var pixels=new uint[64*80];
            for(int t=0;t<20;t++)for(int k=0;k<256;k++)
                pixels[(t/4*16+k/16)*64+t%4*16+k%16]=DarkTreeInk(_regionTiles[28+t][k]);
            return pixels;
        }

        private uint[] ClassicTree(int width,int height)
        {
            var source=DarkTreePicture();
            if(width==64 && height==80)return source;
            var pixels=new uint[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                pixels[y*width+x]=source[y*80/height*64+x*64/width];
            return pixels;
        }

        private static int RegionIdentity(int kind,bool classic)=>classic && kind is >=10 and <=15?kind+30:kind;

        private uint[] ClassicFloor(int kind,int variant)=>_regionTiles[kind switch {
            10=>variant%9==0?15:14,11=>16,12=>17,13=>19,14=>88,_=>25}];

        private GroveInk ClassicVines()
        {
            var colors=_regionTiles.Skip(28).Take(20).SelectMany(p=>p).Where(c=>c!=0).Distinct().OrderBy(ValueOf).ToArray();
            uint At(double t)=>colors[(int)((colors.Length-1)*t)];
            return new(At(.15),At(.35),At(.65),At(.4),At(.55),At(.8));
        }

        private uint[] ClassicProp(int kind)
        {
            var pixels=(uint[])_regionTiles[79+kind].Clone();
            RemoveExteriorGround(pixels,16,16,_regionTiles[88].ToHashSet());
            return pixels;
        }

        private uint[] ClassicBoulder(int size)
        {
            if(size==1)return ClassicProp(1);
            var pixels=new uint[32*32];
            for(int t=0;t<4;t++)for(int y=0;y<16;y++)
                Array.Copy(_regionTiles[83+t],y*16,pixels,(t/2*16+y)*32+t%2*16,16);
            RemoveExteriorGround(pixels,32,32,_regionTiles[88].ToHashSet());
            return pixels;
        }

        private void ClassicWater(PixelPoint p,Contour shore,DecorBook.Mark ground)
        {
            var floor=ArtFor(ground.Tile);var water=_regionTiles[87];
            // Native dark outline and an uneven narrow bank, sampled in world pixels.
            uint ink=_regionTiles[79].Where(c=>c!=0).MinBy(c=>ValueOf(c));
            var pixels=new uint[256];int surface=0;
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                int k=y*16+x;double d=shore.Sample(p.X*16+x,p.Y*16+y).d;
                double bank=1.4+.7*((x+y)&1);
                pixels[k]=d<bank?floor[k]:d<bank+1.6?ink:water[k];
                if((x&7)==4 && (y&7)==4 && d>=3)surface|=8<<((y/8*2+x/8)*4);
            }
            int detail=Canopy[p]=Variant(pixels);
            Output[p]=ground with {Terrain="auto:lake",Under=ground.Tile,Detail=detail,
                Foot=-1,Surface=surface,Bank=0,WaterArt=true,ClassicDark=true,Plant=0};
        }

        private void PaintClassicDark()
        {
            var safe=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();ReserveCrossings(safe);
            if(_w._project.Start is {Room:null} start && start.Map==_w._open.Id)
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)safe.Add(new(start.X+i,start.Y+j));
            var map=SourceMap;var top=SourceTop;
            var free=_mask.Where(p=>!safe.Contains(p) && top[p.Y,p.X]<0 &&
                (_known.GetValueOrDefault(p) is not {} m?OpenSoil(map[p.Y,p.X]):
                 m.Crossing==null && m.Stamp==null && (m.Terrain=="wild:soil" || Plateau(m)))).ToHashSet();
            DecorBook.Mark Ground(PixelPoint p)=>_known.GetValueOrDefault(p)??new(map[p.Y,p.X],0);
            int brush=Species.SelectedIndex;
            if(brush is 20 or 32)
            {
                var shore=new Contour((x,y)=>free.Contains(new(x,y)),true);
                foreach(var p in free)ClassicWater(p,shore,Ground(p));
                return;
            }
            if(_density.Value<=0)return;
            bool tree=brush==19,boulder=brush==23;
            int width=tree?4:boulder?2:1,height=tree?5:width;
            var art=tree?DarkTreePicture():boulder?ClassicBoulder(2):ClassicProp(brush switch{25=>1,21=>2,22=>3,_=>0});
            var used=new HashSet<PixelPoint>();var spacing=new Spacing(this,free);
            foreach(var p in free.OrderBy(p=>Noise(p.X,p.Y,217)))
            {
                if(used.Contains(p) || used.Count>0 && Noise(p.X,p.Y,218)>_density.Value*(tree?28:100))continue;
                bool fit=true;var floor=Ground(p);
                for(int j=0;j<height;j++)for(int i=0;i<width;i++)
                {
                    var q=new PixelPoint(p.X+i,p.Y+j);
                    if(!free.Contains(q) || used.Contains(q) || Ground(q).Rise!=floor.Rise)fit=false;
                }
                var foot=new PixelPoint(p.X+(tree?1:0),p.Y+height-1);
                if(!fit || tree && !spacing.CanPlant(foot,TreeGap))continue;
                string stamp=tree || boulder?Guid.NewGuid().ToString("N"):null;
                for(int j=0;j<height;j++)for(int i=0;i<width;i++)
                {
                    var q=new PixelPoint(p.X+i,p.Y+j);used.Add(q);
                    var piece=new uint[256];
                    for(int y=0;y<16;y++)Array.Copy(art,((j*16+y)*width+i)*16,piece,y*16,16);
                    if(!piece.Any(c=>c!=0))continue;
                    var m=Ground(q);bool solid=tree?j==height-1 && i is 1 or 2:boulder && j==height-1;
                    int id=Canopy[q]=Variant(piece);
                    Output[q]=m with {Terrain=stamp!=null?"wild:tree":"wild:plant",Stamp=stamp,
                        Foot=stamp==null?0:p.Y+height,Under=m.Tile,Tile=solid?Variant(ArtFor(m.Tile),1):m.Tile,
                        Crown=stamp==null?-1:id,Detail=stamp==null?id:-1,
                        ClassicDark=true,Plant=tree?23:boulder?0:brush switch{25=>Flint,21=>5,22=>6,_=>Bramble}};
                    if(solid)spacing.TreeBase(q);
                }
            }
        }
    }
}
