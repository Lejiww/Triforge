using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private uint[] ArtFor(int tile)=>TerrainPictures.GetValueOrDefault(tile)??
            _w._openPicture.TilePictures.GetValueOrDefault(tile)??_w.UpperPixels(tile)??FieldTile(tile);

        private void PaintLandscape(Landscape plan)
        {
            var lower=SourceMap;
            DecorBook.Mark Ground(PixelPoint p)=>Output.GetValueOrDefault(p)??new(lower[p.Y,p.X],0);
            void Limit(Func<PixelPoint,bool> keep)
            {
                foreach(var p in Output.Keys.Where(p=>!keep(p)).ToArray())Output.Remove(p);
                foreach(var p in Canopy.Keys.Where(p=>!keep(p)).ToArray())Canopy.Remove(p);
            }
            var ground=plan.Ground;
            if(ground.Values.Any(t=>t!=Local))
            {
                PaintRegions(ground);
                Limit(ground.ContainsKey);
            }
            int seed=_seed;
            _seed=plan.WaterSeed;
            _density.Value=Math.Clamp(Dial("Blending"),10,100);
            if(plan.Water.Count>0 && plan.WetClimate>=8 && ClassicDark)
            {
                var shore=new Contour((x,y)=>plan.Water.Contains(new(x,y)),true);
                foreach(var p in plan.Water)ClassicWater(p,shore,Ground(p));
            }
            else if(plan.Water.Count>0 && plan.WetClimate>=8)
            {
                var shore=new Contour((x,y)=>plan.Water.Contains(new(x,y)) || _known.GetValueOrDefault(new(x,y)) is {Terrain:"dark:pool"} m && IsLava(m)==(plan.WetClimate==12),true);
                foreach(var p in plan.Water)
                {
                    var g=Ground(p);
                    int id=Canopy[p]=Variant(SpringTile(p,shore,ArtFor(g.Tile),out int surface,plan.WetClimate==12));
                    Output[p]=g with{Terrain="dark:pool",Under=g.Tile,Detail=id,Surface=surface,Plant=PoolKind(plan.WetClimate==12),WaterArt=true};
                }
            }
            else if(plan.Water.Count>0)
            {
                // PlanTerrain reads the saved map. Keep the freshly composed
                // floor for each bank so Shore samples this draft's biome.
                var beds=plan.Water.Where(Output.ContainsKey).ToDictionary(p=>p,p=>Output[p]);
                _mask=plan.Water;
                try {PlanTerrain();}
                finally {_mask=new();}
                foreach(var (p,bed) in beds)
                    if(bed.Terrain=="wild:soil" && Output.TryGetValue(p,out var lake) && lake.Terrain=="auto:lake")
                        Output[p]=lake with {Under=bed.Tile,Biome=bed.Biome,GroundSource=bed.GroundSource,ClassicDark=bed.ClassicDark};
                Limit(p=>plan.Water.Contains(p) || ground.ContainsKey(p));
            }
            HashSet<PixelPoint> net=null;
            Contour road=null;
            if(plan.Paths.Count>0)
            {
                net=plan.Paths.Concat(_known.Where(k=>k.Value.Terrain=="auto:path" || k.Value.Ramp).Select(k=>k.Key)).ToHashSet();
                road=new Contour((x,y)=>net.Contains(new(x,y)),Dial("Width")==1);
                foreach(var p in plan.Paths)
                {
                    var g=Ground(p);
                    Output[p]=g with {Tile=PathBlend(p,net,g.Tile,road,plan.PathClimate),Under=g.Tile,Terrain="auto:path",Foot=-1};
                }
            }
            if(plan.Water.Count>0 && plan.WetClimate<8 || plan.Paths.Count>0)
            {
                // Only reflow the new shapes. Saved shores, map events and all
                // existing stamps are read for context but never overwritten.
                var soil=Output.Where(k=>k.Value.Terrain=="wild:soil").ToArray();
                foreach(var (p,_) in soil)Output.Remove(p);
                ContactDetails();
                Limit(p=>plan.Water.Contains(p) || plan.Paths.Contains(p));
                foreach(var (p,m) in soil)Output[p]=m;
                if(plan.WetClimate==4)
                foreach(var p in plan.Water)
                {
                    var m=Output[p];
                    int behavior=m.Surface<0?0x8888:m.Surface;
                    for(int q=0;q<4;q++)if(((behavior>>(q*4))&15)==8)behavior|=1<<(q*4);
                    var under=ArtFor(m.Tile);
                    var artwork=m.Detail<0?new uint[256]:(uint[])ArtFor(m.Detail).Clone();
                    for(int i=0;i<256;i++)
                    {
                        uint c=artwork[i]==0?under[i]:artwork[i];
                        if(ShoreMotion.Wet(c))artwork[i]=Tint(c,_atlas.Colors[5][2],(c&255)>130?16:43);
                    }
                    int id=Canopy[p]=Variant(artwork);
                    Output[p]=m with {Surface=behavior,Detail=id,WaterArt=true};
                }
            }
            if(road!=null)FinishRoadEdges(plan.Paths,net,road,
                p=>ground.ContainsKey(p) && !_landings.Contains(p),_=>plan.PathClimate);
            _seed=plan.PlantSeed;
            var heights=new Dictionary<PixelPoint,Hill>();
            int vines=Dial("Vines");
            foreach(var (p,h) in plan.Hills.Concat(plan.Crags))
                heights[p]=h with {Ivy=Noise(p.X,p.Y,723)<vines*100?1:-1};
            PaintHills(heights);
            // A wall decoration belongs to its face, not to the free-standing
            // stamps. Follow changes of height and leave each ramp uncovered.
            foreach(var p in heights.Keys)
            {
                if(!Output.TryGetValue(p,out var m) || m.Terrain!="auto:hill" || m.Ramp || m.Surface<=0 ||
                    m.Crossing!=null || m.Stamp!=null || m.Detail>=0 || _landings.Contains(p))continue;
                int family=FloraFamily(plan.PlantClimate);
                bool crystal=family==11 && !ClassicDark;
                int power=crystal?Dial("Crystals"):vines;
                if(Noise(p.X,p.Y,1334)>=power*(17+54*Region(p.X/4.7,p.Y/4.7,1263)))continue;
                var next=m with {Plant=crystal?Seam:CliffHerb+family};
                var pixels=ArtFor(m.Tile);
                var art=crystal?Outcrop(p,next,pixels):LedgePlant(p,next,pixels);
                Output[p]=next with {Detail=Canopy[p]=Variant(art)};
            }
            Limit(p=>ground.ContainsKey(p) || heights.ContainsKey(p) || plan.Paths.Contains(p) || plan.Water.Contains(p));
            _seed=seed;
        }

        private void GrowLandscape(Landscape plan,bool replay=false)
        {
            var map=SourceMap;
            var spacing=new Spacing(this);
            var clear=plan.Ground.Keys.Where(p=>!_landings.Contains(p) && !plan.Water.Contains(p) && !plan.Paths.Contains(p) && !plan.RouteCells.Contains(p) &&
                (!Output.TryGetValue(p,out var m) || Plateau(m) || m.Terrain=="wild:soil")).ToHashSet();
            var busy=new HashSet<PixelPoint>();
            var keepClear=new HashSet<PixelPoint>();
            int space=Dial("Spacing"),cluster=Dial("Clustering"),biome=FloraFamily(plan.PlantClimate);
            double scale=4+Dial("Region size")*.12;
            if(space>=34)
            foreach(var p in plan.Paths.Concat(plan.Hills.Where(k=>k.Value.Ramp).Select(k=>k.Key)))
                keepClear.UnionWith(Around(p,space>=80?2:1));

            void Stamp(PixelPoint p,Growth part)
            {
                var m=Output.GetValueOrDefault(p)??new DecorBook.Mark(map[p.Y,p.X],0);
                bool large=part.Stamp!=null;
                int id=Canopy[p]=Variant(part.Pixels);
                int tile=part.Solid?Variant(ArtFor(m.Tile),1):m.Tile;
                Output[p]=m with {Tile=tile,Terrain=large?"wild:tree":"wild:plant",Under=m.Tile,
                    Crown=large?id:-1,Detail=large?-1:id,Plant=part.Plant,Foot=part.Foot,Stamp=part.Stamp,TreeDepth=part.TreeDepth};
                busy.Add(p);
                if(part.Solid || part.Plant is 4 or Flint or Bramble)
                {
                    spacing.Accept(p,part.Solid || part.Plant==Flint);
                    if(space>=55)keepClear.UnionWith(Around(p,space>=88?2:1));
                }
            }
            foreach(var (p,part) in plan.Plants.Concat(plan.Stone))Stamp(p,part);
            if(replay)return;
            var access=new WalkMap(this);

            bool Fits(PixelPoint p,int w,int h)
            {
                int rise=Output.GetValueOrDefault(p)?.Rise??0;
                for(int j=0;j<h;j++)for(int i=0;i<w;i++)
                {
                    var q=new PixelPoint(p.X+i,p.Y+j);
                    if(!clear.Contains(q) || busy.Contains(q) || (Output.GetValueOrDefault(q)?.Rise??0)!=rise)return false;
                }
                return true;
            }
            void Add(PixelPoint p,bool mineral,Growth part)
            {
                (mineral?plan.Stone:plan.Plants).Add(p,part);
                Stamp(p,part);
            }
            int rocks=Dial("Rocks"),crystals=Dial("Crystals"),power=Dial("Tree density");
            int petals=Dial("Flowers"),brush=Dial("Underbrush"),ivy=Dial("Vines"),erosion=Dial("Erosion");
            bool geo=!Frozen("Geology"),flora=!Frozen("Vegetation");
            double Abundance(PixelPoint p)=>Math.Clamp(1+(PatchNoise(p,331,scale)-.5)*cluster*.046,.02,2.3);
            var atlas=new Dictionary<(int,int),uint[]>();
            // Fit whole crowns before detailing the open gaps. Every trunk
            // receives a solid lower tile and shares a sorting base with its crown.
            foreach(var p in clear.OrderBy(p=>Noise(p.X,p.Y,381)))
            {
                if(busy.Contains(p))continue;
                int x=p.X,y=p.Y;
                bool crystal=geo && (!ClassicDark || biome<8) && Noise(x,y,303)<crystals*13;
                if(!crystal && (!flora || Noise(x,y,382)>=power*19*Abundance(p)))continue;
                int roll=Noise(x,y,383)%100;
                int kind=crystal?19:biome switch{
                    11 when !ClassicDark=>Cap,>=8 when ClassicDark=>23,8 when roll<45=>23,3 when roll<71=>2,0 when roll is >=45 and <60=>2,_=>3};
                bool young=IsYoung(p,381);
                if(!crystal && kind!=Cap && (kind!=23 || young))
                {
                    DecorBook.Mark Floor(PixelPoint q)=>Output.GetValueOrDefault(q)??new(map[q.Y,q.X],0);
                    PlantStand(p,biome,Noise(x,y,347)%4,young,!young && kind==2,GroupTrees(p,381),
                        clear,busy,spacing,Floor,null,keepClear,null,(q,g)=>Add(q,false,g),access);
                    continue;
                }
                var (w,h)=TreeSize(kind);
                if(crystal)w=h=Noise(x,y,721)<3800?1:2;
                if(kind==Cap){w=young?2:3+roll%2;h=w==4?4:3;}
                if(!Fits(p,w,h))continue;
                int v=Noise(x,y,347)%4;
                int feet=h-1;
                int stem=kind==Cap?(w==2?v%2:1):crystal?0:w/2-1;
                var anchor=new PixelPoint(x+stem,y+feet);
                bool FitsBase(PixelPoint q)=>!keepClear.Contains(q) && (crystal?spacing.CanPlace(q,true,true):spacing.CanPlant(q,TreeGap));
                if(!FitsBase(anchor))continue;
                bool pair=kind==Cap?w==4:w>1;
                if(pair && !FitsBase(new(anchor.X+1,anchor.Y)))continue;
                if(access!=null && !access.CanBlock(anchor,pair?2:1,1))continue;
                uint[] art=null;
                if(kind!=23 && !atlas.TryGetValue((kind*10+w,v),out art))
                    atlas[(kind*10+w,v)]=art=crystal?Formation(w,v):Mushroom(w,v);
                string stamp=Guid.NewGuid().ToString("N");
                for(int j=0;j<h;j++)for(int i=0;i<w;i++)
                {
                    var q=new PixelPoint(x+i,y+j);
                    var piece=new uint[256];
                    if(kind==23)
                    {
                        for(int k=0;k<256;k++)
                        {
                            uint c=_regionTiles[28+j*4+i][k];
                            piece[k]=DarkTreeInk(c);
                        }
                    }
                    else for(int r=0;r<16;r++)Array.Copy(art,((j*16+r)*w+i)*16,piece,r*16,16);
                    if(!piece.Any(c=>c!=0))continue;
                    bool solid=j==feet && (i==stem || pair && i==stem+1);
                    Add(q,crystal,new(HillPlant(piece,Output.GetValueOrDefault(q),solid,j==h-1),kind,solid,y+h,stamp));
                    if(solid && !crystal)spacing.TreeBase(q);
                }
            }
            foreach(var p in clear)
            {
                if(busy.Contains(p))continue;
                int x=p.X,y=p.Y,v=Noise(x,y,754)%6;
                // Look at permanent edges and tree stamps only. Earlier
                // little plants must not bias the rest of the scan line.
                bool bank=false,ledge=false,shade=false,verge=false;
                foreach(var step in Steps)
                {
                    var q=Move(p,step);
                    var neighbour=RouteMark(q);
                    bank|=Wet(neighbour);
                    ledge|=neighbour?.Terrain=="auto:cliff" || OnHill(neighbour) && neighbour.Surface>0;
                    shade|=neighbour?.Terrain=="wild:tree" && neighbour.Plant!=19;
                    verge|=neighbour?.Terrain=="auto:path" || neighbour?.Ramp==true;
                }
                double stoneRate=ledge?14+erosion*.17:bank?8+erosion*.08:verge?1.5:3.6+erosion*.043;
                bool rock=geo && Noise(x,y,510)<rocks*stoneRate;
                if(rock && (keepClear.Contains(p) || !spacing.CanPlace(p,true)))rock=false;
                int type=0;
                if(rock)type=Flint;
                else if(geo && !ClassicDark && Climate.SelectedIndex==11 && Noise(x,y,775)<crystals*14)type=Seam;
                else if(flora)
                {
                    double n=Abundance(p);
                    double flowers=verge?22:shade?5:bank?10:13;
                    if(Noise(x,y,512)<petals*flowers*n)type=biome>=8?21+v%2:5;
                    else if(Noise(x,y,513)<ivy*(shade || ledge?9:2)*n)type=7;
                    else if(Noise(x,y,514)<brush*(bank || shade?32:18)*n)
                        type=bank || shade || verge?(v<4?6:8):v<2?4:v<4?6:8;
                    if(type==4 || biome>=8 && type is >=4 and <=8)
                        type=keepClear.Contains(p) || !spacing.CanPlace(p,false)?(biome<8?6:0):Bramble;
                }
                if(type==0)continue;
                if(access!=null && type is Flint or Bramble && !access.CanBlock(p,1,1))continue;
                var art=type switch{
                    Seam=>Outcrop(p,Output.GetValueOrDefault(p)??new(map[y,x],0),ArtFor(Output.GetValueOrDefault(p)?.Tile??map[y,x])),
                    Flint or Bramble=>RegionalProp(FloraFamily(rock?Climate.SelectedIndex:biome),type,v),21 or 22=>SpectralFlower(type,v),_=>Flora(type,v)};
                if(ClassicDark && type is 21 or 22)type=type==21?5:6;
                Add(p,rock || type==Seam,new(HillPlant(art,Output.GetValueOrDefault(p),false,true),type,false));
            }
        }
    }
}
