using Avalonia;
using Avalonia.Threading;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal async Task DrawContinent(Continent plan,int trees,Action<string> progress,ShapeWindow previous=null,WorldArtSource source=null)
        {
            async Task Stage(string message)
            {
                progress?.Invoke(message);
                await Dispatcher.UIThread.InvokeAsync(()=>{},DispatcherPriority.Background);
            }
            // A virtual, unoccupied field. Scenery and event locks on the
            // reference field never leak into the new continent.
            _classicOverride=plan.Geography.ClassicDark;
            _seed=plan.LayoutSeed;
            _atlas=previous?._atlas??source?.Atlas??await GameEngine.Squares(plan.Dark?NightLook:_w.LookArea);
            _regionTiles=previous?._regionTiles??source?.Regions??await LoadRegionTiles();
            if(source!=null){source.Atlas=_atlas;source.Regions=_regionTiles;progress?.Invoke("Drawing ground");}
            _known=new();_propsOnMap=new();Existing=new();
            _workingGround=new int[_height,_width];_workingTop=new int[_height,_width];
            _workingMarks=new();
            var levels=new Dictionary<PixelPoint,Hill>();
            var floors=WorldFloors(plan);
            int Kind(int x,int y)=>floors[Math.Clamp(y,0,_height-1),Math.Clamp(x,0,_width-1)];
            var inks=new uint[9][];
            var ids=new int[9];var fixedEdges=new bool[9];
            var rim=new HashSet<PixelPoint>();
            for(int y=0;y<_height;y++)
            {
                if(y%16==0)await Stage($"Blending biomes  ·  {100*y/_height}%");
                for(int x=0;x<_width;x++)
                {
                    var p=new PixelPoint(x,y);
                    int kind=Kind(x,y);
                    bool water=plan.Water.Contains(p);
                    bool edge=false,coast=false;
                    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                    {
                        ids[3*(j+1)+i+1]=Kind(x+i,y+j);
                        edge|=ids[3*(j+1)+i+1]!=kind;
                        if(water && (uint)(x+i)<_width && (uint)(y+j)<_height && !plan.Water.Contains(new(x+i,y+j)))coast=true;
                    }
                    // There is no need for unique blended seabed tiles under
                    // deep ocean. Only the waterline exposes their pixels.
                    uint[] pixels=RegionalFloor(RegionIdentity(kind,ClassicDark),p,52);
                    if(edge && (!water || coast))
                    {
                        for(int i=0;i<9;i++)inks[i]=ids[i]==kind?pixels:RegionalFloor(RegionIdentity(ids[i],ClassicDark),p,52);
                        pixels=RegionEdge(p,ids,inks,fixedEdges,plan.Geography.Blend);
                    }
                    int floor=Variant(pixels);
                    _workingGround[y,x]=floor;_workingTop[y,x]=-1;
                    var m=new DecorBook.Mark(floor,0,"wild:soil",Biome:plan.Soil[y,x],ClassicDark:plan.Dark && ClassicDark,GroundSource:52);
                    if(water)
                    {
                        int roll=Noise(x,y,804);
                        int pool=roll<180?726:roll<970?740:717;
                        m=m with {Tile=pool,Terrain="auto:lake",Foot=-1,Under=floor,Surface=0x8888,
                            Bank=kind is Dunes or Sand?1:kind is Stone or 11 or 14 or 15?2:0};
                        if(coast)rim.Add(p);
                    }
                    else if(plan.Rise[y,x]>0)
                    {
                        _known[p]=m;
                        levels[p]=new(plan.Rise[y,x],plan.Ramps.Contains(p),Noise(x,y,809)<plan.Geography.Vines*100?1:-1);
                    }
                    Output[p]=m;
                }
            }
            await Stage("Tracing shores and shallows…");
            if(plan.Dark && ClassicDark)
            {
                // Preserve native water collision underneath the Classic palette, including
                // at the outside edge where the sea continues beyond the world rectangle.
                var shore=new Contour((x,y)=>(uint)x>=_width || (uint)y>=_height || plan.Water.Contains(new(x,y)),true);
                int deep=Variant(_regionTiles[87]);
                foreach(var p in plan.Water)
                {
                    var m=Output[p];
                    if(!rim.Contains(p)){Output[p]=m with{Detail=deep,WaterArt=true};continue;}
                    ClassicWater(p,shore,m with{Tile=m.Under});
                    Output[p]=Output[p] with{Tile=m.Tile};
                }
            }
            else
            {
                var near=new HashSet<PixelPoint>();
                foreach(var p in rim)for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++)
                {
                    var q=new PixelPoint(p.X+i,p.Y+j);
                    if(plan.Water.Contains(q))near.Add(q);
                }
                var surf=new Dictionary<PixelPoint,uint[]>();
                string Tag(PixelPoint p)=>(uint)p.X>=_width || (uint)p.Y>=_height || plan.Water.Contains(p)?"auto:lake":null;
                uint[] Canvas(PixelPoint p)
                {
                    if(!surf.TryGetValue(p,out var pixels))surf[p]=pixels=new uint[256];
                    return pixels;
                }
                Shore(near,Tag,p=>Output.GetValueOrDefault(p)?.Bank??0,_=>true,Canvas,plan.Geography.Blend);
                foreach(var (p,px) in surf)
                {
                    int id=Variant(px);
                    Output[p]=Output[p] with{Detail=id,WaterArt=true,Surface=_surface.GetValueOrDefault(p,0x8888)};
                }
            }
            await Stage("Cutting passes and mountain trails…");
            // The front lip extends into the row above the planned opening.
            // Open that row too, without cutting the next tier or a road.
            foreach(var foot in plan.Ramps)
            {
                var top=new PixelPoint(foot.X,foot.Y-1);
                if(levels.TryGetValue(foot,out var slope) && levels.TryGetValue(top,out var upper) &&
                    upper.Level==slope.Level)
                    levels[top]=upper with {Ramp=true};
            }
            PaintHills(levels,detached:true);
            if(plan.Dark)BiomePools(plan);
            var road=new Contour((x,y)=>plan.Road.Contains(new(x,y)),true);
            // Sample the arid region at world pixel positions on either side
            // of each tile edge. A road can cross sand without a hard seam.
            double SandAt(int x,int y)=>Kind(x,y) is Sand or Dunes?1:0;
            double SandMix(int x,int y)
            {
                int ix=(x-8)>>4,iy=(y-8)>>4;
                double u=((x-8&15)+.5)/16,v=((y-8&15)+.5)/16;
                double Row(int row)=>(1-u)*SandAt(ix,row)+u*SandAt(ix+1,row);
                return (1-v)*Row(iy)+v*Row(iy+1);
            }
            foreach(var p in plan.Road)
            {
                var m=Output[p];
                if(m.Rise>0 || m.Terrain=="auto:lake")throw new InvalidOperationException("A pass is blocked.");
                int path=PathBlend(p,plan.Road,m.Tile,road,m.Biome==15?12:0);
                if(SandAt(p.X,p.Y)>0 || SandMix(p.X*16,p.Y*16)>0 || SandMix(p.X*16+15,p.Y*16)>0 ||
                    SandMix(p.X*16,p.Y*16+15)>0 || SandMix(p.X*16+15,p.Y*16+15)>0)
                {
                    // On pale earth the usual track has almost the same ink
                    // as the beach. Compress the sand beneath the tread.
                    var grain=(uint[])GroundPixels(path).Clone();
                    for(int i=0;i<grain.Length;i++)
                    {
                        int x=p.X*16+i%16,y=p.Y*16+i/16;
                        double d=road.Sample(x,y).d;
                        int value=(int)Math.Round(SandMix(x,y)*Math.Clamp((d-1.5)*.43,0,1)*4);
                        if(value>0)grain[i]=Shade(grain[i],100-4*value);
                    }
                    path=Variant(grain);
                }
                Output[p]=m with {Terrain="auto:path",Foot=-1,Under=m.Tile,Tile=path};
            }
            FinishRoadEdges(plan.Road,plan.Road,road,_=>true,p=>Output[p].Biome==15?12:0);
            if(plan.Geography.Falls)PlanFalls(new Landscape(),plan);
            plan.Reserve.UnionWith(plan.Bare);
            await Stage("Growing woodlands and shoreline plants…");
            _seed=plan.Geography.SceneryLock>0?plan.Geography.SceneryLock^(plan.Dark?0x576b1:0):plan.Seed;
            if(trees>0 && plan.Geography.Crystals>0 && (!plan.Dark || !ClassicDark))WorldCrystals(plan,trees);
            for(int n=0;n<plan.Hubs.Length;n++)
            {
                if(source!=null && n%3==0)await Stage("Growing scenery");
                if(plan.Dark)PopulateTwilight(plan,n,trees);else PopulateRegion(plan,n,trees);
            }
            DressVerge(plan,trees*plan.Geography.Verge/100);
            _seed=plan.Seed;
        }

        private bool WorldPlantSite(PixelPoint p)
        {
            var m=Output[p];
            return m.Terrain=="wild:soil" || m.Terrain=="auto:hill" && Plateau(m) &&
                m.Detail<0 && m.Crown<0 && m.Cascade==null && m.Crossing==null && m.Stamp==null;
        }

        // Keep crowns apart without reserving the gaps against flowers or ground cover.
        private static void SpaceTrees(HashSet<PixelPoint> buffer,PixelPoint p,int width,int height,int gap)
        {
            if(gap==0)return;
            for(int y=-gap;y<height+gap;y++)
            for(int x=-gap;x<width+gap;x++)buffer.Add(new(p.X+x,p.Y+y));
        }

        // Use global coordinates for age patches and open glades, including across seams.
        private bool YoungTree(Continent land,PixelPoint p)
        {
            int amount=land.Geography.Saplings;
            if(amount==0 || amount==100)return amount==100;
            double patch=Region(p.X/8d,p.Y/8d,2870)-.5;
            return Noise(p.X,p.Y,2871)<100*amount+Math.Min(amount,100-amount)*patch*1.5*land.Geography.Detail;
        }

        private bool Clearing(Continent land,PixelPoint p,double scale)=>
            land.Geography.Clearings>0 && !land.Forest.Contains(p) &&
            Region(p.X/(scale*1.6),p.Y/(scale*1.6),2872)<land.Geography.Clearings*.007;

        private void PopulateRegion(Continent a,int n,int density)
        {
            if(density<=0)return;
            var origin=a.Origin(n);
            var free=a.Cells(n).Where(p=>WorldPlantSite(p) && !a.Reserve.Contains(p) && !_sparseWorld.Contains(p)).ToHashSet();
            var buffer=new HashSet<PixelPoint>();
            double detail=a.Geography.Detail/100d;
            double scale=6.5*(a.Geography.Clusters/100d);
            // Respect the entire footprint, including the crown and shadow.
            // A stamp is never split between two independently editable maps.
            foreach(var p in free.OrderBy(p=>Noise(p.X,p.Y,817)).ToArray())
            {
                if(!free.Contains(p))continue;
                int kind=Output[p].Biome;
                int chance=kind switch{Woods=>98,Glade=>14,Marsh or Reeds=>20,Upland=>9,_=>0};
                // Most raised land is stone or upland. Allow sparse highland trees there too.
                if(Output[p].Rise>0 && kind is Stone or Upland)chance=kind==Stone?24:42;
                if(a.Forest.Contains(p))chance=220;
                double grove=Region(p.X/scale,p.Y/scale,820);
                double cluster=a.Forest.Contains(p)?1:1+detail*(a.Geography.Clumping/65d)*(Math.Clamp((grove-.32)*5,0,2.3)-1);
                if(Noise(p.X,p.Y,819)>=chance*density*(a.Geography.Trees/100d)*(.33+grove)*cluster)continue;
                if(Clearing(a,p,scale))continue;
                bool young=YoungTree(a,p);
                int type=kind==Woods && Noise(p.X,p.Y,821)<2200?2:3;
                var (width,height)=young?(3,3):TreeSize(type);
                if(p.X+width>origin.X+a.Wide(n) || p.Y+height>origin.Y+a.Tall(n))continue;
                bool fits=true;
                for(int j=0;j<height && fits;j++)for(int i=0;i<width;i++)
                    if(buffer.Contains(new(p.X+i,p.Y+j)) || !free.Contains(new(p.X+i,p.Y+j)) ||
                        Output[new(p.X+i,p.Y+j)].Rise!=Output[p].Rise){fits=false;break;}
                if(!fits)continue;
                SpaceTrees(buffer,p,width,height,a.Geography.TreeGap);
                int variant=Noise(p.X,p.Y,823)%4;
                double local=Region(p.X/14.0,p.Y/14.0,834);
                int family=kind switch{Marsh or Reeds=>4,Upland=>5,Woods when local<.32=>3,
                    _ when local>.68=>2,_ when local<.47=>1,_=>0};
                if(WorldStand(a,p,family,young,free,buffer))continue;
                var tree=young?Sapling(family,variant):type==2 || family==0?WildTree(type,variant):RegionalTree(family,variant);
                string stamp=Guid.NewGuid().ToString("N");
                for(int j=0;j<height;j++)for(int i=0;i<width;i++)
                {
                    PixelPoint q=new(p.X+i,p.Y+j);
                    free.Remove(q);
                    var piece=new uint[256];
                    for(int k=0;k<16;k++)Array.Copy(tree,((j*16+k)*width+i)*16,piece,k*16,16);
                    if(!piece.Any(c=>c!=0))continue;
                    var m=Output[q];
                    bool trunk=young?j==2 && i==1:(j==height-2 || type==2 && j==height-1) && (i==width/2-1 || i==width/2);
                    Output[q]=m with {Terrain="wild:tree",Stamp=stamp,Foot=p.Y+height,Under=m.Tile,
                        Tile=trunk?Variant(GroundPixels(m.Tile),1):m.Tile,Crown=Variant(piece)};
                }
            }
            var rocks=new HashSet<PixelPoint>();
            bool NearStone(PixelPoint p,int gap)
            {
                for(int j=-gap;j<=gap;j++)for(int i=-gap;i<=gap;i++)
                    if(rocks.Contains(new(p.X+i,p.Y+j)))return true;
                return false;
            }
            foreach(var p in free)
            {
                var m=Output[p];int kind=m.Biome;
                int chance=kind switch{Stone or Dunes or Sand=>10,Marsh or Woods or Reeds=>43,_=>26};
                int roll=Noise(p.X,p.Y,827)%100;
                int plant=kind switch {Stone or Dunes or Sand=>roll<29?9:8,Marsh or Reeds=>roll<35?7:6,
                    Woods=>roll<25?4:6,_=>roll<30?5:roll<93?6:8};
                double bed=Region(p.X/4.4,p.Y/4.4,1827);
                if(detail>0 && Noise(p.X,p.Y,1828)<detail*10000)
                {
                    if(kind is Stone or Upland or Dunes or Sand || m.Rise>0 && bed<.54)plant=roll<25?9:8;
                    else if(kind is Marsh or Reeds)plant=bed>.57?7:6;
                    else if(bed>.62)plant=5;
                    else if(kind==Woods && bed<.3)plant=4;
                }
                if(m.Rise>0 && plant is 4 or 9)plant=8;
                int power=plant is 8 or 9?a.Geography.Rocks:a.Geography.Plants;
                double pattern=1+a.Geography.Clumping/100d*(Math.Clamp((bed-.34)*6,0,3.2)-1);
                pattern*=HabitatRate(a,p,plant);
                if(kind is Stone or Dunes or Sand)pattern*=1+1.25*detail;
                if(Noise(p.X,p.Y,826)>=chance*density*(power/100d)*(.22+Region(p.X/5.5,p.Y/5.5,825))*pattern)continue;
                if(m.Rise>0)
                {
                    Output[p]=m with{Plant=plant,Detail=Variant(Flora(plant,Noise(p.X,p.Y,828)%6))};
                    continue;
                }
                if(plant is 4 or 9)
                {
                    int gap=1+a.Geography.Spacing/35;
                    if(NearStone(p,gap))continue;
                    rocks.Add(p);
                }
                int v=Noise(p.X,p.Y,828)%6;
                int item=plant==9?Flint:plant==4?Bramble:plant;
                int family=kind switch{Stone or Upland=>5,Marsh or Reeds=>4,Dunes or Sand=>6,Woods=>3,_=>0};
                var art=item is Flint or Bramble?RegionalProp(family,item,v):Flora(item,v);
                Output[p]=m with {Terrain="wild:plant",Plant=item,Under=m.Tile,Detail=Variant(art)};
            }
        }
    }
}
