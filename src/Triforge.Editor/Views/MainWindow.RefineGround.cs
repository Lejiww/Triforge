using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Replacing a map16 with a plain custom square must never flatten a
        // trigger, a solid quadrant, a bridge, or an interactive ground tile.
        private readonly Dictionary<int,bool> _openSoil=new();
        private bool OpenSoil(int id)
        {
            if(_openSoil.TryGetValue(id,out bool ok))return ok;
            if(NativeDecoration(id) || !RegionalGround(id))return _openSoil[id]=false;
            // A custom square has one type. Leave mixed native quadrants intact.
            return _openSoil[id]=id>=BookMap.OwnBase || _w._tiles.Types(id).Distinct().Count()==1;
        }
        private int SoilBehavior(int id)=>id>=BookMap.OwnBase?0:_w._tiles.Types(id).First();

        private static int SoilKind(int id)=>id switch {
            52 or 53=>Local,198=>Stone,742 or 748 or 749=>Marsh,894=>Reeds,
            1710=>Sand,1767=>Dunes,1990=>10,>=BookMap.OwnBase=>Sample+id,_=>0};

        private int Habitat(PixelPoint p)
        {
            var m=_known.GetValueOrDefault(p);
            return m?.Biome>0?m.Biome:SoilKind(m?.RefineBase>0?m.RefineBase-1:_w.Painted[p.Y,p.X]);
        }

        // A ring of open cells keeps a way around each new solid footprint.
        // Previously placed foundations participate in the next test, so two
        // harmless placements can't join up and close a narrow neck.
        private bool ReserveRoots(HashSet<PixelPoint> land,HashSet<PixelPoint> roots,PixelPoint p,int width,int height)
        {
            int heightLevel=_known.GetValueOrDefault(p)?.Rise??0;
            for(int y=-1;y<=height;y++)for(int x=-1;x<=width;x++)
            {
                var q=new PixelPoint(p.X+x,p.Y+y);
                if(!land.Contains(q) || roots.Contains(q) || (_known.GetValueOrDefault(q)?.Rise??0)!=heightLevel)return false;
                if(x>=0 && y>=0 && x<width && y<height && Habitat(q)==13)return false;
            }
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)roots.Add(new(p.X+x,p.Y+y));
            return true;
        }

        // A tile ID can represent a detail variant or a complete old seam.
        // Compare the two facing strips against the variation inside each
        // texture. Never stamp the far edge of an old corner onto this one.
        private static bool Abrupt(uint[] a,uint[] b,int dx,int dy)
        {
            static int Difference(uint c,uint d)=>
                Math.Abs((int)(c&255)-(int)(d&255))+Math.Abs((int)(c>>8&255)-(int)(d>>8&255))+
                Math.Abs((int)(c>>16&255)-(int)(d>>16&255));
            int jump=0,detail=0,across=0;
            int step=dx+16*dy;
            int count=dx*dy==0?16:4;
            for(int k=0;k<count;k++)
            {
                int x=dx==0?k:dx<0?0:15,y=dy==0?k:dy<0?0:15;
                int i=16*y+x,j=i-step*15;
                if(count==4){int inset=(k%2)*dx+(k/2)*16*dy;i-=inset;j+=inset;}
                int contrast=Difference(a[i],b[j]);
                jump+=contrast;
                if(contrast>=34)across++;
                detail+=Difference(a[i],a[i-step])+Difference(b[j],b[j+step]);
            }
            return across*4>=count*3 && jump>count*44 && jump>detail;
        }

        // Use the *saved* neighbors, not the partially written preview. This
        // also lets a masked pass meet terrain just outside its selection.
        private void RefineGround(bool all)
        {
            var map=_w.Painted;
            var upper=_w.UpperOf(_w.OpenKey);
            var safe=new HashSet<PixelPoint>();
            ReserveCrossings(safe);
            void Reserve(int x,int y)
            {
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)safe.Add(new(x+i,y+j));
            }
            foreach(var e in _w._events)Reserve(e.X,e.Y);
            if(_w._project.Start is {Room:null} s && s.Map==_w._open.Id)Reserve(s.X,s.Y);
            foreach(var prop in _propsOnMap)
                foreach(var p in prop.Cells)safe.Add(p);

            // The clean ID survives save/reopen. Re-rolling a seed never
            // darkens an already darkened tile or erodes a hand-drawn edge.
            int Original(PixelPoint p,DecorBook.Mark m)=>m?.RefineBase>0?m.RefineBase-1:map[p.Y,p.X];
            // For a live stroke only its one-tile border can influence Join.
            if(!all && _mask.Count==0)return;
            int left=all?0:_mask.Min(p=>p.X),right=all?_width-1:_mask.Max(p=>p.X);
            int top=all?0:_mask.Min(p=>p.Y),bottom=all?_height-1:_mask.Max(p=>p.Y);
            int x0=Math.Max(0,left-1),y0=Math.Max(0,top-1);
            int x1=Math.Min(_width-1,right+1),y1=Math.Min(_height-1,bottom+1);
            var material=new int[y1-y0+1,x1-x0+1];
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                var p=new PixelPoint(x,y);
                var m=_known.GetValueOrDefault(p);
                if((Finishing?m!=null && m.Terrain!="wild:soil":
                    m?.Biome>0 || m!=null && (m.RefineBase<=0 || m.Terrain!="wild:soil")) ||
                    safe.Contains(p) || upper[y,x]>=0)continue;
                int src=Original(p,m);
                if(OpenSoil(src))material[y-y0,x-x0]=SoilKind(src);
            }
            int[] kinds=new int[9];
            var ink=new uint[9][];
            var fixedEdge=new bool[9];
            uint[] Join(PixelPoint p,uint[] floor)
            {
                int here=material[p.Y-y0,p.X-x0];
                if(here==0)return floor;
                bool mixed=false;
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                {
                    int index=4+j*3+i;
                    var q=new PixelPoint(Math.Clamp(p.X+i,0,_width-1),Math.Clamp(p.Y+j,0,_height-1));
                    int other=material[q.Y-y0,q.X-x0];
                    var sample=other==0 || other==here?null:GroundPixels(Original(q,_known.GetValueOrDefault(q)));
                    if(sample==null || !Abrupt(floor,sample,i,j))
                    {
                        kinds[index]=here;ink[index]=floor;continue;
                    }
                    mixed=true;
                    kinds[index]=other;
                    var facing=ink[index]=new uint[256];
                    int flip=(i!=0?15:0)|(j!=0?240:0);
                    for(int k=0;k<256;k++)facing[k]=sample[k^flip];
                }
                return mixed?RegionEdge(p,kinds,ink,fixedEdge):floor;
            }
            int level=Finishing?60:Level(3),salt=1361+_soilPass*73+Climate.SelectedIndex*193;
            double scale=Finishing?6:2+Level(4)*.09;
            var tileset=_w._project.Tilesets?.FirstOrDefault(t=>t.Id==_w._project.Map(_w._open.Id).Tileset);
            int used=Existing?.Count??tileset?.Types?.Length??0;
            // Leave space for new stamps. Blend real contacts before spending
            // capacity on optional flecks and leaves in open ground.
            int start=Extra.Count;
            var work=new List<(PixelPoint p,DecorBook.Mark m,int src,uint[] art,int border)>();
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++)
            {
                var p=new PixelPoint(x,y);
                if(!all && !_mask.Contains(p) || safe.Contains(p) || upper[y,x]>=0)continue;
                var m=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                if(m!=null && (m.Terrain!="wild:soil" && !(m.Terrain=="auto:hill" && Plateau(m)) ||
                    m.Stamp!=null || m.Foot!=0 || m.Crown>=0 || m.Detail>=0 || m.Surface>0 || m.Ramp || m.Crossing!=null))continue;
                int src=Original(p,m);
                if(!OpenSoil(src))continue;
                var floor=GroundPixels(src);
                if(floor==null || floor.Any(c=>c>>24!=255))continue;
                var art=level==0 || Finishing && BlendScope.SelectedIndex==4?floor:Join(p,floor);
                // Paving retains its mortar. The existing blend already joins it.
                int border=0;
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                {
                    if(i==0 && j==0)continue;
                    var q=new PixelPoint(x+i,y+j);
                    var n=Output.GetValueOrDefault(q)??_known.GetValueOrDefault(q);
                    int b=n?.Terrain switch {
                        "auto:lake" or "dark:pool"=>4,"auto:cliff"=>3,"auto:path"=>2,
                        "auto:hill" when n.Ramp=>2,"auto:hill" when !Plateau(n)=>3,
                        "wild:tree"=>1,_=>0};
                    border=Math.Max(border,b);
                }
                var mark=m??new DecorBook.Mark(src,0,"wild:soil");
                int id=src;
                if(art!=floor && !art.AsSpan().SequenceEqual(floor) &&
                    (Existing?.Count??used)+Extra.Count<16352)id=Variant(art,SoilBehavior(src));
                if(Finishing && id==src && mark.RefineBase>0)continue;
                if(id!=mark.Tile)Output[p]=mark with {Tile=id,RefineBase=src+1};
                if(id!=src || level==0 || mark.Biome==13 || Finishing && BlendScope.SelectedIndex==1)continue;
                double patch=Region(x/scale+1.4,y/scale-.8,salt);
                if(Noise(x,y,salt+1)>=level*(8+patch*48+border*9))continue;
                work.Add((p,mark,src,floor,border));
            }
            foreach(var (p,m,src,floor,border) in work.OrderBy(a=>Noise(a.p.X,a.p.Y,salt+2)))
            {
                if((Existing?.Count??used)+Extra.Count>=16352 || Extra.Count-start>=768)break;
                int code=m.Biome>0?m.Biome:SoilKind(src);
                int mode=border>0?border:code switch {
                    Marsh or Reeds or 12 or 37=>4,Stone or 11 or 14 or 15 or 34 or 35=>3,
                    Dunes or Sand or 33 or 36=>2,_=>1};
                int v=Noise(p.X,p.Y,salt+3)%6;
                var detail=SoilAccent(floor,mode,v);
                if(detail.AsSpan().SequenceEqual(floor))continue;
                int id=Variant(detail,SoilBehavior(src));
                if(id==m.Tile && m==_known.GetValueOrDefault(p))Output.Remove(p);
                else Output[p]=m with {Tile=id,RefineBase=src+1};
            }
        }

        // Borrow small silhouettes from the field's ground, rock and reed
        // textures. Tint the local pixels instead of bringing a grass matte
        // onto desert, dark-world, or custom art.
        private uint[] SoilAccent(uint[] floor,int mode,int v)
        {
            var art=(uint[])floor.Clone();
            var source=_regionTiles[mode switch {4=>3,3=>0,2=>5,_=>8}];
            int cx=5+v%3*3,cy=v<3?6:10;
            for(int y=1;y<15;y++)for(int x=1;x<15;x++)
            {
                int k=y*16+x,dx=x-cx,dy=y-cy;
                int r=dx*dx+dy*dy*2;
                if(r>32)continue;
                int u=v%2==0?x:15-x;
                int i=(y+v*3)%16*16+(u+v*5)%16;
                int grain=Fleck(x,y,v);
                bool spot=source[i]!=source[0];
                if(mode==1)
                {
                    // Keep complete tufts and reverse their silhouette on alternate variants.
                    if(source[y*16+u]!=_regionTiles[7][0])art[k]=Shade(floor[k],v%3==0?80:86);
                }
                else if(mode==2)
                {
                    if((spot && grain>83 || grain>230) && r<22)art[k]=Shade(floor[k],grain<182?87:114);
                }
                else if(mode==3)
                {
                    int ridge=Math.Abs(dx*2+dy)+Math.Abs(dy)*5;
                    if(ridge<7 && spot)art[k]=Shade(floor[k],dy>=0?73:124);
                    else if(r<27 && grain>228)art[k]=Shade(floor[k],82);
                }
                else if(r+grain%9<22)art[k]=Shade(floor[k],spot?83:91);
            }
            return art;
        }
    }
}
