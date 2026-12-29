using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // IDs are saved on the face, independent of the underlying material.
        // 24 remains the original Crystal Fen seam for existing projects.
        private const int CliffHerb=80;
        private static bool OnRock(int plant)=>plant>=CliffHerb && plant<CliffHerb+11;
        // Scorched scrub shares the wind-blown mountain tree and stone family.
        private int FloraFamily(int climate)=>climate==12?9:ClassicDark && climate==11?8:climate;
        private int LocalFamily(PixelPoint p)
        {
            if(Generating)return FloraFamily(Climate.SelectedIndex);
            if(!Shuffling && GrovePicker.SelectedIndex>0)return FloraFamily(GrovePicker.SelectedIndex-1);
            return Habitat(p) switch {
                Stone or Upland or 34 or 35=>5, Marsh or Reeds or 37=>4,
                Sand or Dunes or 36=>6, Woods=>3, Glade=>7,
                10=>8,11 or 15=>9,12=>10,14=>ClassicDark?8:11,
                _=>_w._project.Map(_w._open.Id).Look switch {
                    0 or 1 or 8 or 9=>3,3 or 4 or 5=>5,48 or 49 or 56 or 57=>6,
                    51 or 59 or 60=>4,64 or 65 or 72 or 73=>8,67 or 68 or 69=>9,
                    112 or 113 or 120 or 121 or 124=>10,_=>0}};
        }

        private uint[] LedgePlant(PixelPoint p,DecorBook.Mark m,uint[] ground,uint[] overlay=null)
        {
            var art=overlay==null?new uint[256]:(uint[])overlay.Clone();
            int family=m.Plant-CliffHerb;
            var ink=ClassicDark && family>=8?ClassicVines():GroveColors[family];
            int v=Fleck(p.X,p.Y,776+family);
            bool Solid(int q)=>(m.Surface>>(q*4)&15)==1;
            var sides=Enumerable.Range(0,4).Where(Solid).ToArray();
            if(sides.Length==0)return art;
            int quad=sides[v%sides.Length];
            bool full=Solid(quad^1);
            int x=full?6+(v>>3)%4:4+8*(quad%2);
            int y=quad<2?5:11;
            uint At(int i)=>overlay!=null && overlay[i]!=0?overlay[i]:ground[i];
            void Put(int dx,int dy,uint c)
            {
                int i=x+dx,j=y+dy;
                if((uint)i<16 && (uint)j<16)art[j*16+i]=c;
            }
            // Sample the exposed stone rather than inventing a strip of dirt.
            // The root and its contact shadow stay inside the solid quadrant.
            int spread=full?4+v%3:3;
            for(int u=-spread;u<=spread;u++)
            {
                int yy=(u+v)%3==0?1:0;
                int k=(y+yy)*16+x+u;
                Put(u,yy,Shade(At(k),55));
                if(Math.Abs(u)<spread)Put(u,yy-1,Tint(At(k-16),ink.Deep,65));
                if((u+v)%2==0)Put(u,yy+1,Shade(At(k+16),74));
            }
            bool hanging=family is 0 or 1 or 3 or 4 or 8 or 10;
            int n=full?2+v%2:1;
            for(int i=0;i<n;i++)
            {
                int offset=n==1?0:i*6/(n-1)-3;
                int sign=(v+i)%2==0?-1:1;
                int h=hanging?Math.Min(14-y,3+(i*3+v)%7):Math.Min(y,2+(v+i*2)%4);
                for(int j=0;j<h;j++)
                {
                    int dx=offset+sign*j/4,dy=hanging?j:-j-1;
                    Put(dx+1,dy,BarkInk);
                    Put(dx,dy,j%3==1?ink.Tip:ink.Leaf);
                    if(j%2==0){Put(dx-sign,dy-1,ink.Tip);Put(dx-sign*2,dy-1,ink.Leaf);}
                }
                int tip=hanging?-1:-Math.Min(y-2,h);
                Sprig(family,v+i,(u,w,c)=>Put(u+offset,w+tip,c));
            }
            return art;
        }

        private void FaceGarden(bool all,HashSet<PixelPoint> safe,int density)
        {
            var upper=_w.UpperOf(_w.OpenKey);
            int salt=1704+_seamPass*71;
            foreach(var (p,old) in _known)
            {
                if(!all && !_mask.Contains(p) || safe.Contains(p) || old.Ramp || old.Stamp!=null || old.Crossing!=null ||
                    old.Terrain is not ("auto:hill" or "auto:cliff") || old.Surface<=0 ||
                    old.Crown>=0 || upper[p.Y,p.X]!=old.Detail || old.Biome==13)continue;
                var m=Output.GetValueOrDefault(p)??old;
                if(m.Stamp!=null || m.Crown>=0 || m.Ramp || m.Surface<=0 || m.Terrain is not ("auto:hill" or "auto:cliff"))continue;
                bool again=OnRock(m.Plant) && m.Terrain=="auto:hill";
                if(!again && (m.Plant!=0 || m.Terrain=="auto:hill" && m.Detail>=0))continue;
                int family=LocalFamily(p);
                double clump=Region(p.X/4.7,p.Y/4.7,salt+34);
                bool place=density>0 && (!Generating && _mask.Count==1 ||
                    Noise(p.X,p.Y,salt)<density*(Generating?17+45*clump:39+55*clump));
                if(!place)
                {
                    if(again && Generating){Canopy[p]=-1;Output[p]=m with {Detail=-1,Plant=0};}
                    continue;
                }
                var floor=GroundPixels(m.Tile)??_w.UpperPixels(m.Tile)??FieldTile(m.Tile);
                var face=m.Detail<0 || again?null:GroundPixels(m.Detail)??_w.UpperPixels(m.Detail);
                if(!again && m.Detail>=0 && face==null)continue;
                var next=m with {Plant=family==11?Seam:CliffHerb+family};
                var px=family==11?Outcrop(p,next,floor,face):LedgePlant(p,next,floor,face);
                Output[p]=next with {Detail=Canopy[p]=Variant(px)};
            }
        }

        private void RegionalShrubs(HashSet<PixelPoint> open,HashSet<PixelPoint> used,Spacing spacing,
            Func<PixelPoint,DecorBook.Mark> mark,HashSet<PixelPoint> roots,int power,int brush)
        {
            if(power<=0)return;
            int salt=850+_seamPass*79;
            bool Single(PixelPoint p)=>!Generating && !_mask.Contains(new(p.X-1,p.Y)) && !_mask.Contains(new(p.X+1,p.Y))
                && !_mask.Contains(new(p.X,p.Y-1)) && !_mask.Contains(new(p.X,p.Y+1));
            foreach(var p in open.OrderBy(p=>Single(p)?-1:Noise(p.X,p.Y,salt+2)))
            {
                if(used.Contains(p) || roots!=null && Habitat(p)==13)continue;
                int x=p.X,y=p.Y,family=LocalFamily(p);
                double band=Region(x/4.5,y/4.5,salt);
                int stones=family switch {5 or 9=>63,6=>55,3 or 4 or 7=>27,_=>38};
                bool rock=Generating?Noise(x,y,salt+3)<stones*100:brush==29;
                if(!Single(p) && Noise(x,y,salt+4)>=power*(Generating?9+20*band:100))continue;
                if(!spacing.CanPlace(p,rock) || roots!=null && !ReserveRoots(open,roots,p,1,1))continue;
                var m=mark(p);
                if(OnHill(m) && !Plateau(m) || m.Crossing!=null || m.Stamp!=null)continue;
                int kind=rock?Flint:Bramble;
                var art=RegionalProp(family,kind,Noise(x,y,salt+5)%6);
                int detail=Canopy[p]=Variant(art);
                Output[p]=m with {Terrain="wild:plant",Under=m.Tile,Detail=detail,Plant=kind};
                spacing.Accept(p,rock);used.Add(p);
            }
        }

        private void LocalBrush()
        {
            int brush=Species.SelectedIndex,power=(int)_density.Value;
            var safe=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            ReserveCrossings(safe);
            if(_w._project.Start is {Room:null} s && s.Map==_w._open.Id)
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)safe.Add(new(s.X+x,s.Y+y));
            if(brush==30){FaceGarden(false,safe,power);return;}
            var upper=_w.UpperOf(_w.OpenKey);
            var map=_w.Painted;
            var open=new HashSet<PixelPoint>();
            var cleared=new Dictionary<PixelPoint,DecorBook.Mark>();
            var area=_mask;
            if(brush==31 && Shape.SelectedIndex!=0 && _mask.Count==1)
            {
                area=new HashSet<PixelPoint>();
                foreach(var center in _mask)
                for(int y=center.Y-1;y<=center.Y+1;y++)for(int x=center.X-1;x<=center.X+1;x++)
                    if((uint)x<_width && (uint)y<_height)area.Add(new(x,y));
            }
            bool cover=false,protectedCell=false,occupied=false;
            foreach(var p in area)
            {
                var m=_known.GetValueOrDefault(p);
                int top=upper[p.Y,p.X],tile=map[p.Y,p.X];
                if(safe.Contains(p) || m?.Crossing!=null || m?.Design!=null || m?.Piece!=null ||
                   m?.Stamp!=null || m?.Ramp==true || m?.Cascade!=null || m?.WaterArt==true ||
                   m!=null && (m.Tile!=tile || m.Surface>0))
                {protectedCell=true;continue;}
                if(m is {Plant:>0,Detail:>=0,Crown:<0} && top==m.Detail &&
                   (m.Terrain=="wild:plant" && m.Tile==m.Under || Plateau(m)) &&
                   m.Plant is 5 or 6 or 7 or 8 or 21 or 22)
                {
                    if(ReplaceCover.IsChecked!=true){cover=true;continue;}
                    cleared[p]=m with{Plant=0,Detail=-1,Terrain=Plateau(m)?m.Terrain:"wild:soil"};
                }
                else if(top>=0 || m!=null && !Plateau(m) && m.Terrain is not ("wild:soil" or null) ||
                        (m==null || m.Terrain==null) && !OpenSoil(tile))
                {occupied=true;continue;}
                open.Add(p);
            }
            DecorBook.Mark Mark(PixelPoint p)=>cleared.GetValueOrDefault(p)??_known.GetValueOrDefault(p)??new(map[p.Y,p.X],0);
            string size=brush==31?"3 x 3":brush==27?"4 x 5":"1 x 1";
            _plantReason=power==0?"Raise density above zero.":cover?"Enable Replace grass and flowers to plant here.":
                $"Needs a level {size} patch. "+(protectedCell?"Avoid paths, events, walls and crossings.":
                occupied?"Check upper tiles and existing objects.":ClosePlanting.IsChecked!=true?"Try Allow closer planting.":"Keep the trunk clear of obstacles.");
            var used=new HashSet<PixelPoint>();
            var spacing=new Spacing(this,open);
            if(brush is 27 or 31)
            {
                var fen=open.Where(p=>LocalFamily(p)==11).ToHashSet();
                if(!ClassicDark && fen.Count>0){FenCaps(fen,used,spacing,Mark,power,null);open.ExceptWith(fen);}
                ScatterStands(open,used,spacing,Mark,null,power);
            }
            else RegionalShrubs(open,used,spacing,Mark,null,power,brush);
        }
    }
}
