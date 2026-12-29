using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // All coordinates in the plan are world tiles. Only the export step uses
    // local coordinates, including for a coast or a hill cut by a map edge.
    internal sealed partial class Continent
    {
        internal const int Size=32;
        internal readonly int Columns,Rows,Seed,Scale,LayoutSeed;
        private readonly int[] _x,_y;
        internal int Width=>_x[^1];
        internal int Height=>_y[^1];
        internal int Wide(int n)=>_x[n%Columns+1]-_x[n%Columns];
        internal int Tall(int n)=>_y[n/Columns+1]-_y[n/Columns];
        internal PixelPoint Origin(int n)=>new(_x[n%Columns],_y[n/Columns]);
        internal int At(int x,int y)
        {
            if((uint)x>=Width || (uint)y>=Height)return -1;
            int col=0,row=0;
            while(x>=_x[col+1])col++;
            while(y>=_y[row+1])row++;
            return row*Columns+col;
        }
        internal bool RoomForRamp(PixelPoint p)
        {
            int n=At(p.X,p.Y);var q=Local(n,p);
            return q.X>=2 && q.X<=Wide(n)-4 && q.Y>=2 && q.Y<=Tall(n)-4;
        }
        internal Continent(int columns,int rows,int seed,int fieldWidth=0,int fieldHeight=0,
            int scale=0,bool passes=false,Continent echo=null,int? layoutSeed=null)
        {
            Columns=columns;Rows=rows;Seed=seed;LayoutSeed=layoutSeed??seed;Scale=echo?.Scale??scale;
            // Shared cut lines keep the entire river and both lanes of every
            // crossing aligned. Different axis lengths give every field its own size.
            int[] Cuts(int count,int fixedSize,int salt)
            {
                var cuts=new int[count+1];
                if(Scale==3)
                {
                    for(int i=1;i<=count;i++)cuts[i]=128*i;
                    return cuts;
                }
                var rng=new Random(LayoutSeed^salt);
                var lengths=Enumerable.Range(0,count).Select(i=>Scale==0 || count==1?
                    (fixedSize>0?fixedSize:Size):(Scale==1?40:56)+8*(int)Math.Round(4.0*i/(count-1)))
                    .OrderBy(_=>rng.Next()).ToArray();
                for(int j=0;j<count;j++)cuts[j+1]=cuts[j]+lengths[j];
                return cuts;
            }
            _x=echo?._x??Cuts(columns,fieldWidth,0x58a017);
            _y=echo?._y??Cuts(rows,fieldHeight,0x439abcd);
            Soil=new int[Height,Width];Rise=new int[Height,Width];HeightMap=new double[Height,Width];
            Hubs=new PixelPoint[columns*rows];
            District=new int[Hubs.Length];
        }
        internal bool Dark;
        internal int ExtraRoads;
        internal readonly List<PixelPoint> Outlets=new();
        internal int Home=>(Rows/2)*Columns+Columns/2;
        internal readonly int[,] Soil,Rise;
        internal readonly double[,] HeightMap;
        internal readonly HashSet<PixelPoint> Water=new(),Road=new(),Reserve=new(),Ramps=new(),River=new();
        internal readonly PixelPoint[] Hubs;
        internal sealed record Link(int A,int B,bool East,int Lane,double Cost);
        internal readonly List<Link> Links=new();
        internal PixelPoint Local(int n,PixelPoint p)=>new(p.X-Origin(n).X,p.Y-Origin(n).Y);
        internal PixelPoint Gate(Link link,bool fromA,int inset,int offset=0)
        {
            var o=Origin(fromA?link.A:link.B);
            int a=fromA?(link.East?Wide(link.A):Tall(link.A))-1-inset:inset,b=link.Lane+offset;
            return new(o.X+(link.East?a:b),o.Y+(link.East?b:a));
        }
        internal IEnumerable<PixelPoint> Cells(int n)
        {
            var o=Origin(n);
            for(int y=o.Y;y<o.Y+Tall(n);y++)for(int x=o.X;x<o.X+Wide(n);x++)yield return new(x,y);
        }
        internal static string Biome(int kind)=>Biome(kind,false);
        internal static string Biome(int kind,bool classic)=>classic && kind>=10?kind switch {
            10=>"Skull Woods",11=>"Death Mountain",12=>"Misery Mire",13=>"Dark ruins",14=>"Dark field",_=>"Dark wasteland"}:kind switch {
            2=>"Crags",3=>"Highlands",4=>"Fen",5=>"Reedbeds",6=>"Dunes",7=>"Strand",8=>"Woods",10=>"Thornwood",11=>"Ash Peaks",12=>"The Mire",13=>"Ruins",14=>"Crystal Fen",15=>"Volcanic badlands",_=>"Meadows"};
        internal int ClimateOf(int n)=>Cells(n).Where(p=>!Water.Contains(p)).GroupBy(p=>Soil[p.Y,p.X])
            .OrderByDescending(g=>g.Count()).First().Key;
        internal string Name(int n)=>$"{(char)('A'+n%Columns)}{1+n/Columns} · {Biome(ClimateOf(n),Geography.ClassicDark)}";
        internal Picture Overview()
        {
            const int s=5;
            var pic=new Picture(Width*s,Height*s);
            void Dot(int x,int y,uint c)
            {
                int j=(y*pic.Width+x)*4;
                pic.Bgra[j]=(byte)c;pic.Bgra[j+1]=(byte)(c>>8);pic.Bgra[j+2]=(byte)(c>>16);pic.Bgra[j+3]=255;
            }
            for(int y=0;y<Height;y++)for(int x=0;x<Width;x++)
            {
                PixelPoint p=new(x,y);
                uint c=Water.Contains(p)?(HeightMap[y,x]>-.08?0x409ba7u:0x315881u):
                    Soil[y,x] switch {2=>0x978783u,3=>0x98ac72u,4=>0x457e73u,5=>0x5c9980u,
                        6=>0xc99758u,7=>0xe4c080u,8=>0x306340u,_=>0x79a557u};
                if(Dark && Geography.ClassicDark)c=Water.Contains(p)?0x005b38u:Soil[y,x] switch {
                    10=>0x94915au,11=>0x76643fu,12=>0x858948u,13=>0x746c50u,15=>0x9b874du,_=>0x929558u};
                else if(Dark)c=Water.Contains(p)?0x263257u:Soil[y,x] switch {
                    10=>0x475342u,11=>0x746073u,12=>0x326267u,13=>0x935f58u,15=>0xbf4828u,_=>0x694783u};
                if(Rise[y,x]>=3)c=Dark?0xffcfdfu:0xfff2d9u;
                else if(Dark && Rise[y,x]>0)c=Soil[y,x]==15?(Rise[y,x]>1?0xffc24cu:0xef702du):Rise[y,x]>1?0xf094a2u:0xa5708du;
                else if(Rise[y,x]>0)c=Rise[y,x]>1?0xe0d3bcu:0xb29d83u;
                if(Faults.ContainsKey(p) && !Water.Contains(p))c=Dark?0x512c49u:0x645362u;
                if(Road.Contains(p))c=0xf9dc96;
                bool left=Array.IndexOf(_x,x)>=0,top=Array.IndexOf(_y,y)>=0;
                for(int j=0;j<s;j++)for(int i=0;i<s;i++)
                    Dot(x*s+i,y*s+j,(left && i==0 || top && j==0)?0x213142u:c);
            }
            for(int k=0;k<Hubs.Length;k++)
                for(int j=-7;j<=7;j++)for(int i=-7;i<=7;i++)
                {
                    int r=Math.Abs(i)+Math.Abs(j);
                    if(r<=7)Dot(Hubs[k].X*s+2+i,Hubs[k].Y*s+2+j,r>=5?0x452637u:k==Home?0xff698cu:0xfff3e0u);
                }
            return pic;
        }
    }

    internal sealed partial class ShapeWindow
    {
        internal Continent PlanContinent(int cols,int rows,int seed,int sea,int roads,Continent echo=null,int scale=0,bool passes=false,WorldGeography landscape=null)
        {
            bool single=cols==1 && rows==1 && echo!=null;
            if(!single && (cols is <2 or >5 || rows is <2 or >5))throw new ArgumentOutOfRangeException();
            var style=landscape??echo?.Geography??WorldGeography.Standard;
            _seed=style.LayoutLock>0 && !single?style.LayoutLock^(echo==null?0:0x576b1):seed;
            var a=new Continent(cols,rows,seed,scale:scale,passes:passes,echo:echo,layoutSeed:_seed){Dark=echo!=null,ExtraRoads=roads,Geography=style};
            var bias=style.Bias(a.Dark);
            double coast=1+(style.Coast-50)*.014,patch=Math.Pow(2,(style.Patches-50)/50d);
            double curves=style.Bends/50d;
            double contrast=single?0:style.Contrast/100d,detail=single?0:style.Detail/100d;
            double hillScale=15*patch*(style.HillSize/100d);
            double hillLine=.65-(style.Hills-50)*(.008+.005*contrast);
            int w=a.Width,h=a.Height;
            double[,] z=a.HeightMap;
            // A custom field can be 256 × 256 with just one 16K blend sheet.
            // Broader ridges and banks keep its contour detail within the budget.
            // A multi-map continent still gets its ordinary, per-region scale.
            double spread=single?Math.Max(1,w*h/13200.0):1+a.Scale*.22;
            double N(double x,double y,int salt)=>Region(x/spread,y/spread,salt)-.5;
            bool Inside(int x,int y)=>(uint)x<w && (uint)y<h;
            var damp=new double[h,w];
            var uplift=new double[h,w];
            double radians=style.Angle*Math.PI/180,cs=Math.Cos(radians),sn=Math.Sin(radians);
            double prevailing=Noise(0,0,994)<5000?1:-1;
            // A warped continental shelf, a rainy windward flank and a broken
            // mountain spine. Climate is continuous even across four-map joins.
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                double u=(x+.5)/w*2-1,v=(y+.5)/h*2-1;
                double dx=u+.24*coast*N(x/27.0,y/27.0,701),dy=v+.25*coast*N(x/27.0,y/27.0,702);
                double noise=.49*N(x/21.0,y/21.0,704)+.19*N(x/8.0,y/8.0,705)+.075*N(x/3.0,y/3.0,706);
                noise*=coast;
                double axis=u*cs-v*sn,along=v*cs+u*sn;
                double spine=Math.Abs(axis+.27*Math.Sin(along*4+_seed%9)+.38*N(x/23.0,y/22.0,710))/(style.RidgeWidth/100d);
                uplift[y,x]=.60-spine*.82-along*.65+.56*N(x/hillScale,y/hillScale,711);
                if(detail>0)
                {
                    double grain=Region(x/(hillScale*.53),y/(hillScale*.53),1710);
                    uplift[y,x]+=(grain-.5)*.63*detail;
                }
                damp[y,x]=.52+u*.45*prevailing+.68*N(x/(24*patch),y/(24*patch),712)+.19*N(x/(8*patch),y/(8*patch),713)+(style.Rain-50)*.007;
                damp[y,x]-=(style.Temperature-50)*.007;
                double edge=Math.Min(Math.Min(x,w-1-x),Math.Min(y,h-1-y));
                double radius=Math.Sqrt(dx*dx+dy*dy);
                double shelf=style.Landform switch {
                    1=>.27-radius*.42+.27*Math.Cos(8*dx)*Math.Cos(7*dy),
                    2=>Math.Min(1.12-radius,radius-.36),
                    3=>Math.Max(.62-radius,.22-Math.Abs(dx-.18*Math.Sin(dy*4))-.26*Math.Max(0,-dy)),
                    4=>1.18-radius,
                    _=>.91-radius};
                z[y,x]=Math.Min(shelf+noise-(sea-50)*(.0023+.003*contrast),(edge-1.8)*.055);
                // Retain the continental shelf. Carve new inlets, flooded lowlands and
                // high ridges with an independent, reproducible noise field.
                if(echo!=null)
                {
                    double old=echo.HeightMap[y,x];
                    z[y,x]=Math.Min((edge-1.8)*.055,old*.70+z[y,x]*.30+
                        .38*N(x/10.0,y/10.0,886)-.047);
                    uplift[y,x]+=.17+.46*N(x/9.0,y/9.0,887)+.09*echo.Rise[y,x];
                }
            }
            // Locate a clearing on each sheet, favouring existing inland ground.
            for(int n=0;n<a.Hubs.Length;n++)
            {
                if(echo!=null){a.Hubs[n]=echo.Hubs[n];continue;}
                var o=a.Origin(n);
                int wide=a.Wide(n),tall=a.Tall(n),margin=a.Scale>0?14:7;
                double cx=o.X+wide/2-1+N(n,1,716)*wide*.34375,cy=o.Y+tall/2-1+N(n,2,716)*tall*.34375;
                a.Hubs[n]=a.Cells(n).Where(p=>p.X-o.X>=margin && p.X-o.X<wide-margin && p.Y-o.Y>=margin && p.Y-o.Y<tall-margin)
                    .MaxBy(p=>Math.Min(.28,z[p.Y,p.X])-.009*(Math.Abs(p.X-cx)+Math.Abs(p.Y-cy))
                        +.19*N(p.X/7.0,p.Y/7.0,714));
            }
            void Raise(PixelPoint p,double radius)
            {
                int reach=(int)Math.Ceiling(radius);
                for(int j=-reach;j<=reach;j++)for(int i=-reach;i<=reach;i++)
                {
                    int x=p.X+i,y=p.Y+j;
                    if(!Inside(x,y))continue;
                    double d=radius-Math.Sqrt(i*i+j*j)+1.65*N(x/3.5,y/3.5,720)+
                        Math.Max(0,3.75*N(x/9.0,y/9.0,721));
                    if(x<2 || x>=w-2 || y<2 || y>=h-2)continue;
                    if(d>0)z[y,x]=Math.Max(z[y,x],d*.042);
                }
            }
            foreach(var hub in a.Hubs)Raise(hub,6.7+a.Scale*2.5+contrast*(1.6+a.Scale*1.2));

            // Choose one shared pass per possible border. A minimum spanning
            // tree reaches all sheets, optional loops give alternate routes.
            var choices=new List<Continent.Link>();
            for(int n=0;n<a.Hubs.Length;n++)foreach(bool east in new[]{true,false})
            {
                int other=n+(east?1:cols);
                if(other>=a.Hubs.Length || east && other%cols==0)continue;
                var best=new Continent.Link(n,other,east,0,double.PositiveInfinity);
                int size=east?a.Tall(n):a.Wide(n),margin=a.Scale==0?6:13;
                for(int lane=margin;lane<=size-margin-2;lane++)
                {
                    var next=best with {Lane=lane};
                    double price=3.8*N(n,lane/5.0,east?750:751);
                    foreach(bool side in new[]{true,false})
                    {
                        var hub=a.Hubs[side?n:other];
                        var gate=a.Gate(next,side,4);
                        price+=.061*(Math.Abs(hub.X-gate.X)+Math.Abs(hub.Y-gate.Y));
                        for(int i=0;i<=5;i++)
                        {
                            var p=a.Gate(next,side,i);
                            price+=Math.Max(0,.10-z[p.Y,p.X])*3;
                        }
                    }
                    // Close the old pass and favor borders the other world left closed.
                    if(echo!=null && echo.Links.FirstOrDefault(l=>l.A==n && l.B==other) is {} old)
                    {
                        if(Math.Abs(old.Lane-lane)<5)continue;
                        price+=2.5;
                    }
                    if(price<best.Cost)best=next with{Cost=price};
                }
                choices.Add(best);
            }
            var group=Enumerable.Range(0,a.Hubs.Length).ToArray();
            // Connect each district internally before selecting its single approach.
            foreach(var link in choices.Where(e=>a.District[e.A]==a.District[e.B]).OrderBy(e=>e.Cost))
            {
                int first=group[link.A],last=group[link.B];
                if(first==last && (Noise(link.A,link.B,752)>=roads*100 || link.Cost>6+3*a.Scale))continue;
                for(int i=0;i<group.Length;i++)if(group[i]==last)group[i]=first;
                a.Links.Add(link);
            }
            void Track(PixelPoint p)
            {
                if(!a.Road.Add(p))return;
                // A route on an existing field may cross the outer sea buffer.
                // Keep both lanes on dry ground right through the transfer.
                if(single)z[p.Y,p.X]=Math.Max(z[p.Y,p.X],.21);
                Raise(p,3.1+3.1*Region(p.X/8.0,p.Y/8.0,758)+contrast*(1+a.Scale)*2.6*Region(p.X/13d,p.Y/13d,1711));
            }
            void Join(int n,PixelPoint gate)
            {
                var home=a.Hubs[n];var o=a.Origin(n);
                double vx=home.X-gate.X,vy=home.Y-gate.Y,length=Math.Max(1,Math.Sqrt(vx*vx+vy*vy));
                double bend=(Noise(gate.X,gate.Y,762)<5000?-1:1)*(a.Dark?Math.Min(6.5,length*.37):Math.Min(4.5,length*.24))*curves;
                var fringe=new PriorityQueue<PixelPoint,double>();
                var before=new Dictionary<PixelPoint,PixelPoint>();
                var prices=new Dictionary<PixelPoint,double>{{gate,0}};
                fringe.Enqueue(gate,0);
                while(fringe.TryDequeue(out var p,out _))
                {
                    if(p==home)break;
                    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                    {
                        if(i==0 && j==0)continue;
                        int x=p.X+i,y=p.Y+j;
                        int inset=single?3:a.Scale>0?10:4;
                        if(x-o.X<inset || x-o.X>=a.Wide(n)-inset || y-o.Y<inset || y-o.Y>=a.Tall(n)-inset)continue;
                        PixelPoint q=new(x,y);
                        double t=Math.Clamp(((x-gate.X)*vx+(y-gate.Y)*vy)/(length*length),0,1);
                        double drift=((x-gate.X)*vy-(y-gate.Y)*vx)/length-bend*4*t*(1-t);
                        double cost=prices[p]+(i*j!=0?1.41:1)*(a.Road.Contains(q)?.55:
                            .72+.97*Region(x/5.2,y/5.2,760)+Math.Max(0,.07-z[y,x])*19+
                            Math.Max(0,uplift[y,x]-.6)*2+(.26*(1-.87*contrast*Math.Min(curves,1))+(curves<1?(1-curves)*.82:0))*drift*drift+(echo?.Road.Contains(q)==true?2.8:0));
                        if(prices.GetValueOrDefault(q,double.MaxValue)<=cost)continue;
                        prices[q]=cost;before[q]=p;fringe.Enqueue(q,cost);
                    }
                }
                for(var p=home;;p=before[p])
                {
                    int width=single?2:style.RoadWidth;
                    int offset=(width-1)/2;
                    for(int j=0;j<width;j++)for(int i=0;i<width;i++)
                    {
                        var q=new PixelPoint(p.X+i-offset,p.Y+j-offset);
                        if(width<=2 || q.X>o.X+1 && q.Y>o.Y+1 && q.X<o.X+a.Wide(n)-2 && q.Y<o.Y+a.Tall(n)-2)
                            Track(q);
                    }
                    if(width==1 && p!=gate && before[p].X!=p.X && before[p].Y!=p.Y)
                        Track(new(p.X,before[p].Y));
                    if(p==gate)break;
                }
            }
            foreach(var link in a.Links)foreach(bool side in new[]{true,false})
            {
                int lead=a.Scale>0?10:4;
                Join(side?link.A:link.B,a.Gate(link,side,lead));
                for(int i=0;i<=lead;i++)for(int k=0;k<=1;k++)Track(a.Gate(link,side,i,k));
            }
            if(!single && style.Branches>0)
            for(int n=0;n<a.Hubs.Length;n++)
            {
                var o=a.Origin(n);
                int margin=a.Scale>0?10:4;
                for(int i=0;i<style.Branches;i++)
                {
                    double angle=Noise(n,0,3155)*Math.PI/5000+i*Math.PI*2/style.Branches;
                    double dx=Math.Cos(angle),dy=Math.Sin(angle);
                    var targets=a.Cells(n).Where(p=>z[p.Y,p.X]>.04 && !a.Road.Contains(p) &&
                        p.X>=o.X+margin && p.Y>=o.Y+margin && p.X<o.X+a.Wide(n)-margin && p.Y<o.Y+a.Tall(n)-margin);
                    var end=targets.OrderByDescending(p=>(p.X-a.Hubs[n].X)*dx+(p.Y-a.Hubs[n].Y)*dy+
                        4*Region(p.X/6d,p.Y/6d,3156+i)).FirstOrDefault();
                    if(end!=default)Join(n,end);
                }
            }
            if(single)
            {
                // An isolated custom field gets distinct branching paths to inland
                // destinations. Preserve any matching roads from an older world.
                foreach(var q in echo.Outlets)
                {
                    int x=Math.Clamp(q.X,3,w-5),y=Math.Clamp(q.Y,3,h-5);
                    Join(0,new(x,y));
                    for(int j=Math.Min(y,q.Y);j<=Math.Max(y+1,q.Y);j++)
                    for(int i=Math.Min(x,q.X);i<=Math.Max(x+1,q.X);i++)
                    {
                        Track(new(i,j));
                        if(i==1 || i==w-2)Track(new(i==1?0:w-1,j));
                        if(j==1 || j==h-2)Track(new(i,j==1?0:h-1));
                    }
                }
                foreach(int sx in new[]{-1,1})
                {
                    var p=a.Cells(0).Where(t=>t.X>=3 && t.X<=w-5 && t.Y>=3 && t.Y<=h-5)
                        .MaxBy(t=>sx*(t.X-a.Hubs[0].X)+Math.Abs(t.Y-a.Hubs[0].Y)*.75+
                            7*N(t.X/7.0,t.Y/7.0,910+sx));
                    Join(0,p);
                }
            }
            foreach(var p in a.Road)
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)a.Reserve.Add(new(p.X+i,p.Y+j));
            foreach(var hub in a.Hubs)
                for(int j=-3;j<=3;j++)for(int i=-3;i<=3;i++)a.Reserve.Add(new(hub.X+i,hub.Y+j));
            var night=a.Dark && contrast>0?new byte[h,w]:null;
            if(contrast>0)ShapeDistricts(a,damp,uplift,contrast,detail,night);
            if(!single && style.Lakes>0)InlandLakes(a,damp,uplift);
            if(style.Rivers!=0)DrainToSea(a,damp,uplift);
            // Drop detached specks of coast and fill single-cell pinholes.
            var land=new HashSet<PixelPoint>{a.Hubs[a.Home]};
            var flood=new Queue<PixelPoint>(land);
            while(flood.TryDequeue(out var p))
            foreach(var q in new PixelPoint[]{new(p.X-1,p.Y),new(p.X+1,p.Y),new(p.X,p.Y-1),new(p.X,p.Y+1)})
                if(Inside(q.X,q.Y) && z[q.Y,q.X]>0 && land.Add(q))flood.Enqueue(q);
            if(a.Hubs.Any(p=>!land.Contains(p)))throw new InvalidOperationException("Unconnected land pass.");
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                var p=new PixelPoint(x,y);
                if(!land.Contains(p) && !(land.Contains(new(x-1,y)) && land.Contains(new(x+1,y)) &&
                   land.Contains(new(x,y-1)) && land.Contains(new(x,y+1))))a.Water.Add(p);
                double m=damp[y,x]+(style.Wetlands-50)*.009*Region(x/7d,y/7d,3157),r=uplift[y,x];
                if(m<.27)m+=Math.Max(0,.42*N(x/8.0,y/8.0,777));
                a.Soil[y,x]=z[y,x]<.076?(m>.68?Marsh:r>.69?Stone:Sand):
                    r>.81?Stone:r>.57?Upland:m<.235?Dunes:m<.32?Sand:m>.78 && z[y,x]<.23?Reeds:m>.60?Woods:Glade;
                if(a.Dark)
                {
                    int past=echo.Soil[y,x];
                    // Hot, dry ridges continue through map boundaries, including the
                    // dark counterparts of manually generated volcanic fields.
                    double heat=N(x/(26*patch),y/(26*patch),899)+.22*N(x/(8*patch),y/(8*patch),900)-.025;
                    bool hot=past==15 || r>.51 && m<.57 && z[y,x]>.05 && heat>0;
                    a.Soil[y,x]=hot?15:r>.91?11:z[y,x]<.08 || m>.71?12:
                        past is 6 or 7 or 13 || m<.25?13:r>.55 || past is 2 or 14?14:10;
                    if(night!=null)
                    {
                        // Keep the tiled pyramid pavement local to built-up districts.
                        if(style.ClassicDark && a.Soil[y,x]==13)a.Soil[y,x]=m<.25?15:14;
                        if(night[y,x]!=0)a.Soil[y,x]=night[y,x];
                    }
                    if(bias!=null)a.Soil[y,x]=WorldGeography.Choose(a.Soil[y,x],bias,z[y,x],m,r,true,past,heat);
                }
                else if(bias!=null)a.Soil[y,x]=WorldGeography.Choose(a.Soil[y,x],bias,z[y,x],m,r,false,0,0);
                if(style.Hills>0 && !a.Water.Contains(p) && !a.Reserve.Contains(p) && r>hillLine && z[y,x]>.107)
                {
                    int tier=1;
                    while(tier<style.MaxTier && r>hillLine+.36*tier*(style.TierSpacing/100d))tier++;
                    a.Rise[y,x]=tier;
                }
            }
            // Smooth isolated ledges and provide a clear walk up each tier.
            for(int pass=0;pass<style.Erosion;pass++)
            for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++)
            {
                int level=a.Rise[y,x];
                if(level==0)continue;
                if(a.Rise[y-1,x]<level && a.Rise[y+1,x]<level || a.Rise[y,x-1]<level && a.Rise[y,x+1]<level)
                    a.Rise[y,x]=level-1;
            }
            // Isolated outcrops need the same access pass as natural terraces.
            var outcrops=new HashSet<PixelPoint>();
            if(style.Cliffs>0)
            {
                var open=new HashSet<PixelPoint>();
                for(int y=2;y<h-2;y++)for(int x=2;x<w-2;x++)
                {
                    var p=new PixelPoint(x,y);
                    if(!a.Reserve.Contains(p) && !a.Water.Contains(p) && a.Rise[y,x]==0 &&
                        Steps.All(d=>a.Rise[y+d.Y,x+d.X]==0 && !a.Reserve.Contains(Move(p,d))))open.Add(p);
                }
                foreach(var q in Patches(open,style.Cliffs*.0034,851,(4+style.Patches*.17)*.67,style.Weathering*.004,8,style.Cleanup))
                    {a.Rise[q.Y,q.X]=1;outcrops.Add(q);}
            }
            var free=new HashSet<PixelPoint>();
            for(int level=1;level<=style.MaxTier;level++)
            {
                for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++)if(a.Rise[y,x]>=level)free.Add(new(x,y));
                while(free.Count>0)
                {
                    var part=new List<PixelPoint>{free.First()};free.Remove(part[0]);
                    for(int i=0;i<part.Count;i++)
                    {
                        var p=part[i];
                        foreach(var q in new PixelPoint[]{new(p.X-1,p.Y),new(p.X+1,p.Y),new(p.X,p.Y-1),new(p.X,p.Y+1)})
                            if(free.Remove(q))part.Add(q);
                    }
                    var exits=part.Where(p=>a.RoomForRamp(p) &&
                        a.Rise[p.Y,p.X]==level && a.Rise[p.Y+1,p.X]==level-1 &&
                        a.Rise[p.Y,p.X+1]==level && a.Rise[p.Y+1,p.X+1]==level-1 &&
                        a.Rise[p.Y-1,p.X]==level && a.Rise[p.Y-1,p.X+1]==level &&
                        !a.Water.Contains(new(p.X,p.Y+1)) && !a.Water.Contains(new(p.X+1,p.Y+1)))
                        .OrderByDescending(p=>a.Rise[p.Y-2,p.X]==level && a.Rise[p.Y-2,p.X+1]==level)
                        .ThenByDescending(p=>Noise(p.X,p.Y,773)).ToArray();
                    if(outcrops.Contains(part[0]) && exits.Length==0)continue; // Decorative spires without room for a landing.
                    if(exits.Length==0 || part.Count<style.MinHill && !outcrops.Contains(part[0]))
                    {
                        foreach(var p in part)a.Rise[p.Y,p.X]=level-1;
                        continue;
                    }
                    var chosen=new List<PixelPoint>();
                    foreach(var exit in exits)
                    {
                        if(chosen.Any(q=>Math.Abs(q.X-exit.X)+Math.Abs(q.Y-exit.Y)<8))continue;
                        chosen.Add(exit);
                        for(int i=0;i<=1;i++)for(int j=-2;j<=1;j++)
                        {
                            var p=new PixelPoint(exit.X+i,exit.Y+j);
                            if(j==0)a.Ramps.Add(p);
                            a.Reserve.Add(p);
                        }
                        if(chosen.Count>=style.RampCount)break;
                    }
                }
            }
            return a;
        }

        // Route drainage inland from the actual outer sea. Each parent is
        // already connected to open water. Carve only after solving the flow,
        // so a bend cannot accidentally terminate in its own newly cut bank.
        private void DrainToSea(Continent a,double[,] damp,double[,] uplift)
        {
            int w=a.Width,h=a.Height;
            var z=a.HeightMap;
            var outlet=new PixelPoint[h,w];
            var distance=new double[h,w];
            var fringe=new PriorityQueue<PixelPoint,double>();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                distance[y,x]=double.PositiveInfinity;
                if(x!=0 && y!=0 && x!=w-1 && y!=h-1)continue;
                distance[y,x]=0;fringe.Enqueue(new(x,y),0);
            }
            var buffer=new HashSet<PixelPoint>(a.Reserve);
            foreach(var p in a.Reserve)
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)buffer.Add(new(p.X+i,p.Y+j));
            double best=0;
            var spring=new PixelPoint();
            var style=a.Geography;
            bool custom=a.Dark && a.Columns>1 || style.Rivers!=1 || style.Breadth!=100 || style.Coast!=50 || style.Rain!=50 ||
                style.Patches!=50 || style.Bends!=50 || style.Hills!=50;
            var sources=style.Rivers>1?new List<(PixelPoint At,double Rank)>():null;
            while(fringe.TryDequeue(out var p,out double cost))
            {
                if(distance[p.Y,p.X]!=cost)continue;
                double down=z[p.Y,p.X];
                if(down>.09 && !buffer.Contains(p))
                {
                    double weight=Math.Min(cost,Math.Min(w,h)*.60)*(.53+Math.Max(0,uplift[p.Y,p.X])*.53+
                        damp[p.Y,p.X]*.34+.42*Region(p.X/11.0,p.Y/11.0,740));
                    if(weight>best){best=weight;spring=p;}
                    if(sources!=null && (p.X&1)==0 && (p.Y&1)==0)sources.Add((p,weight));
                }
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                {
                    int x=p.X+i,y=p.Y+j;
                    var q=new PixelPoint(x,y);
                    if((uint)x>=w || (uint)y>=h || i==0 && j==0 || a.Reserve.Contains(q))continue;
                    // A channel cannot squeeze diagonally through two reserved banks.
                    // A zero-cost ocean step must also have a shared wet edge.
                    if(custom && i*j!=0 &&
                        ((a.Reserve.Contains(new(x,p.Y)) && a.Reserve.Contains(new(p.X,y))) ||
                         (down<=0 && z[y,x]<=0 && z[p.Y,x]>0 && z[y,p.X]>0)))continue;
                    double climb=Math.Max(0,down-z[y,x]);
                    double next=cost+(down<=0 && z[y,x]<=0?0:(i*j==0?1:1.42)*
                        (.54+1.6*Region(x/5.0,y/5.0,745)+climb*31+(buffer.Contains(q)?7:0)));
                    if(next>=distance[y,x])continue;
                    distance[y,x]=next;outlet[y,x]=p;fringe.Enqueue(q,next);
                }
            }
            if(best<=0)return;
            // All rivers share the same drainage solution. Space the springs,
            // allow confluences, and never cut through a protected road or pass.
            var starts=new List<PixelPoint>();
            var center=new HashSet<PixelPoint>();
            var previous=custom?new Dictionary<PixelPoint,double>():null;
            int reach=(int)Math.Ceiling(5*style.Breadth/100d);
            int separation=Math.Max(10,Math.Min(w,h)/Math.Max(3,style.Rivers));
            for(int channel=0;channel<style.Rivers;channel++)
            {
                if(channel>0)
                {
                    best=0;
                    foreach(var (at,rank) in sources)
                    {
                        if(z[at.Y,at.X]<=.09 || rank<=best)continue;
                        int nearest=int.MaxValue;
                        foreach(var t in starts)
                        {
                            int dx=t.X-at.X,dy=t.Y-at.Y;
                            nearest=Math.Min(nearest,dx*dx+dy*dy);
                        }
                        if(nearest<separation*separation/3)continue;
                        double score=rank*Math.Min(1,nearest/(double)(separation*separation));
                        if(score>best){best=score;spring=at;}
                    }
                    if(best<=0)break;
                }
                var course=new List<PixelPoint>();
                for(var p=spring;distance[p.Y,p.X]>0;p=outlet[p.Y,p.X])
                {
                    if(!center.Add(p))break;
                    course.Add(p);
                }
                if(course.Count==0)break;
                starts.Add(spring);a.Springs++;
                for(int k=0;k<course.Count;k++)
                {
                    var p=course[k];
                    double radius=(1.36+1.09*Region(p.X/6.0,p.Y/6.0,747)+.79*k/course.Count+(k<2?1:0))*(style.Breadth/100d);
                    for(int j=-reach;j<=reach;j++)for(int i=-reach;i<=reach;i++)
                    {
                        int x=p.X+i,y=p.Y+j;
                        if((uint)x>=w || (uint)y>=h || a.Reserve.Contains(new(x,y)))continue;
                        double d=radius-Math.Sqrt(i*i+j*j);
                        damp[y,x]=Math.Max(damp[y,x],.73+.037*d);
                        if(d<=0)continue;
                        previous?.TryAdd(new(x,y),z[y,x]);
                        z[y,x]=Math.Min(z[y,x],-.026*d);
                        a.River.Add(new(x,y));
                    }
                }
            }
            if(!custom)return;
            // A very wide brush can touch land on the far side of a road.
            // Keep only the brush strokes with a four-way route to the sea.
            var wet=new bool[h,w];
            var queue=new Queue<PixelPoint>();
            void Visit(int x,int y)
            {
                if((uint)x>=w || (uint)y>=h || wet[y,x] || z[y,x]>0)return;
                wet[y,x]=true;queue.Enqueue(new(x,y));
            }
            Visit(0,0);
            while(queue.TryDequeue(out var t))
            {
                Visit(t.X-1,t.Y);Visit(t.X+1,t.Y);Visit(t.X,t.Y-1);Visit(t.X,t.Y+1);
            }
            foreach(var (p,original) in previous)
                if(!wet[p.Y,p.X]){z[p.Y,p.X]=original;a.River.Remove(p);}
            a.Springs=starts.Count(s=>wet[s.Y,s.X]);
        }
    }
}
