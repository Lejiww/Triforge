using Avalonia;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Interpolate the signed distances at tile centers. Every tile samples
        // the same world coordinates, so the bank continues across all seams.
        private void Shore(HashSet<PixelPoint> zone,Func<PixelPoint,string> land,Func<PixelPoint,int> bank,
            Func<PixelPoint,bool> editable, Func<PixelPoint,uint[]> canvas,int amount)
        {
            bool Lake(int x,int y)=>land(new(x,y))=="auto:lake";
            var centers=new Dictionary<PixelPoint,double>();
            var coast=new Contour(Lake,true);
            var headland=new Contour((x,y)=>land(new(x,y))=="auto:cliff",true);
            var dryLand=new Contour((x,y)=>!Lake(x,y) && land(new(x,y))!="auto:cliff",true);
            double Center(int x,int y)
            {
                var at=new PixelPoint(x,y);
                if(centers.TryGetValue(at,out var cached))return cached;
                bool wet=Lake(x,y);
                int best=9;
                for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++)
                {
                    int d=i*i+j*j;
                    if(d>0 && d<best && Lake(x+i,y+j)!=wet)best=d;
                }
                double distance=Math.Sqrt(best)*16-8;
                if(best==1)
                {
                    bool l=Lake(x-1,y)==wet,r=Lake(x+1,y)==wet,u=Lake(x,y-1)==wet,d=Lake(x,y+1)==wet;
                    if((!l && !r)||(!u && !d))
                    {
                        int connected=(l?1:0)+(r?1:0)+(u?1:0)+(d?1:0);
                        distance=connected==1?6:16;
                    }
                    else if(l!=r && u!=d)distance=5;
                    else if(l && r && (Lake(x-1,y+(d?-1:1))==wet || Lake(x+1,y+(d?-1:1))==wet))distance=9;
                }
                return centers[at]=wet?distance:-distance;
            }
            static double Lerp(double a,double b,double t)=>a+(b-a)*t;
            double Field(int x,int y)
            {
                int a=(x-8)>>4,b=(y-8)>>4;
                double u=((x-8&15)+0.5)/16,v=((y-8&15)+0.5)/16;
                double baseD=Lerp(Lerp(Center(a,b),Center(a+1,b),u),Lerp(Center(a,b+1),Center(a+1,b+1),u),v);
                double smooth=coast.Sample(x,y).d;
                // Keep thin waterways open while softening the points where
                // inside and outside bends meet a straight stretch.
                double mix=Math.Clamp(.72-Math.Max(0,baseD-smooth-3)*.09,.12,.72);
                return Lerp(baseD,smooth,mix);
            }
            static uint Mix(uint a,uint b,int n)
            {
                uint C(int shift)=>(((a>>shift&255)*(uint)(100-n)+(b>>shift&255)*(uint)n)/100)<<shift;
                return 0xff000000|C(0)|C(8)|C(16);
            }
            uint grass=_atlas.Colors[2][6],mud=_atlas.Colors[2][7];
            uint deep=_atlas.Colors[7][_atlas.Squares[0x1fe][0]];
            uint turf=Shade(grass,78),shade=Shade(grass,59),silt=Mix(mud,0xffa6eaf4,30);
            uint wall=Shade(mud,58),cut=Shade(mud,36);
            uint shallows=Mix(deep,0xffb8c95d,50),shelf=Mix(deep,0xffc6b957,25);
            uint shadeWater=Shade(deep,74),surf=Mix(deep,0xffffffe2,65),spark=Mix(deep,0xffffffed,86);
            // Combine long undulations with short, pixel-stepped notches. The
            // same functions also break the foam and shoals into uneven runs.
            double[] Axis(int size,double offset,double a,double b)
            {
                var f=new double[size];
                for(int j=0;j<size;j++)f[j]=Math.Sin((j+offset)*a)+0.48*Math.Sin((j-offset)*b);
                return f;
            }
            var nx=Axis(_width*16,_seed,.069,.211);
            var ny=Axis(_height*16,_seed+7,.081,.258);
            var fx=Axis(_width*16,47-_seed,.203,.581);
            var fy=Axis(_height*16,_seed+11,.172,.597);
            foreach(var p in zone)
            {
                if(!Lake(p.X,p.Y) || bank(p)<0 || !editable(p) || Center(p.X,p.Y)>29)continue;
                bool sandy=bank(p)==1,rocky=bank(p)==2;
                var floor=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                var regional=floor?.Biome>0 && floor.Under>=0?GroundPixels(floor.Under)??_w.UpperPixels(floor.Under):null;
                bool Other(int dx,int dy)
                {
                    var at=new PixelPoint(p.X+dx,p.Y+dy);
                    return Lake(at.X,at.Y) && bank(at)>=0 && bank(at)!=bank(p);
                }
                bool mixed=Other(-1,0)||Other(1,0)||Other(0,-1)||Other(0,1)||
                    Other(-1,-1)||Other(1,-1)||Other(-1,1)||Other(1,1);
                double Weight(int sx,int sy,int style)
                {
                    var n=new PixelPoint(sx,sy);
                    return (Lake(sx,sy) && bank(n)>=0?bank(n):bank(p))==style?1:0;
                }
                double Blend(int x,int y,int style)
                {
                    int a=(x-8)>>4,b=(y-8)>>4;
                    double u=((x-8&15)+.5)/16,v=((y-8&15)+.5)/16;
                    return Lerp(Lerp(Weight(a,b,style),Weight(a+1,b,style),u),
                        Lerp(Weight(a,b+1,style),Weight(a+1,b+1,style),u),v);
                }
                int ox=p.X*16,oy=p.Y*16;
                bool nearRock=false;
                for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)
                    nearRock|=land(new(p.X+a,p.Y+b))=="auto:cliff";

                uint[] px=null;
                for(int j=0;j<16;j++)for(int i=0;i<16;i++)
                {
                    int x=ox+i,y=oy+j;
                    double dist=Field(x,y);
                    if(dist>28)
                    {
                        if((i&7)==4 && (j&7)==4)SurfaceAt(p,i,j,8);
                        continue;
                    }
                    double sweep=nx[x]+ny[y], detail=fx[x]+fy[y];
                    double beachMix=mixed?Blend(x,y,1):sandy?1:0;
                    double stoneMix=mixed?Blend(x,y,2):rocky?1:0;
                    double boundary=.5+.16*detail+.05*(Noise(x,y,211)%3-1);
                    bool sand=beachMix>boundary,rock=!sand && stoneMix>boundary;
                    double lip=8+2*beachMix+Math.Clamp(1.8*sweep+.65*detail,-3.6,3.6);
                    double z=dist-lip;
                    int speck=Noise(x,y,43);
                    double beach=nx[x]+fy[y]*0.45-ny[y]*0.35;
                    double edge=z+(speck%3-1)*.42;
                    uint color;
                    bool fall=false;
                    if(nearRock && edge<0)
                    {
                        double reach=headland.Sample(x,y).d;
                        fall=reach> -11+detail*.7 && reach>dryLand.Sample(x,y).d+1.5+detail;
                    }
                    if((i&7)==4 && (j&7)==4)
                        SurfaceAt(p,i,j,fall?1:z<1?0:z<5.5?9:8);
                    if(fall && edge<0)
                    {
                        // The continuation of a rock face into the shallows:
                        // the same slanting fissures cross the 16px join.
                        double seam=Math.Abs(Math.Sin(x*.135+y*.057+.5*Math.Sin(y*.22+x*.08)));
                        double grain=.34*Math.Sin(.41*x+.28*y)+.26*Math.Cos(.37*y-.24*x);
                        double toe=edge+grain+.7*detail;
                        int light=toe< -6?65:toe< -3.5?55:toe< -1.6?44:31;
                        if(seam<.095)light-=17;
                        else if(seam<.22)light+=12;
                        color=Shade(mud,Math.Clamp(light+(int)(grain*16),24,88));
                    }
                    else if(sand && edge>=-7.5 && z<1.5)
                    {
                        uint dry=Mix(mud,0xffbbebff,65);
                        color=edge< -6.6 ? turf : edge< -5.8 ? mud : z< -1.3 ?
                            (speck<600?silt:dry) : z<0 ? silt : Shade(silt,87);
                    }
                    else if(rock && edge>=-5.0 && z<1.5)
                    {
                        int band=((x>>2)*3+(y>>2)*7)%5;
                        color=edge< -4 ? turf : edge< -2.5 ? (band==2?wall:Shade(mud,112)) :
                            edge< -.4 ? (band==1?cut:wall) : cut;
                    }
                    else if(edge< -5.3) color=grass;
                    else if(edge< -4.0) color=speck<2500?turf:grass;
                    else if(edge< -2.7) color=speck<2100?grass:turf;
                    else if(edge< -1.5)color=beach>.6?silt:beach<-.7?shade:mud;
                    else if(z<0)color=beach>.6?mud:edge<-.35?wall:cut;
                    else if(z<1.15)color=beach>.6?silt:cut;
                    else if(z<2.7)color=shadeWater;
                    else if(z<3.8 && detail>-.38)color=detail>1.3?spark:surf;
                    else if(z<5.5+2*beachMix+detail*.6)color=shallows;
                    else if(z<8.5+4*beachMix+1.3*detail)color=shelf;
                    else if(z<10+detail && (x+3*y)%9==0)color=shallows;
                    else if(dist<24)color=deep;
                    else continue;
                    if(regional!=null && edge<0 && !fall)
                    {
                        uint landPixel=regional[j*16+i];
                        if(color==grass)color=landPixel;
                        else if(color==turf)color=Shade(landPixel,78);
                        else if(color==shade)color=Shade(landPixel,59);
                    }
                    if(z>5 && z<12 && (x%8<3) && Noise(x>>3,y,63)<amount*2)color=surf;
                    (px??=canvas(p))[j*16+i]=color;
                }
                if(px==null || sandy || rocky || Noise(p.X,p.Y,122)>amount*42)continue;
                // Place a tuft directly in the wet part of the bank. Keep
                // its tips away from the tile edge so no blade is cut off.
                int bx=5+Noise(p.X,p.Y,96)%6,by=0;
                for(int j=8;j<=14;j++)
                {
                    double depth=Field(ox+bx,oy+j)-8-1.8*(nx[ox+bx]+ny[oy+j]);
                    if(depth>=1 && depth<5){by=j;break;}
                }
                if(by==0)continue;
                void Dot(int x,int y,uint c)
                {
                    if((uint)x<16 && (uint)y<16)px[y*16+x]=c;
                }
                for(int k=-4;k<=4;k++)Dot(bx+k,by+1,k%3==0?surf:shadeWater);
                for(int k=-2;k<=2;k++)
                {
                    int h=3+Noise(p.X+k,p.Y,93)%5;
                    for(int v=0;v<=h;v++)
                    {
                        int ix=bx+k+k*v/5;
                        Dot(ix+1,by-v,shade);
                        Dot(ix,by-v,v==h?0xff58bca0:v>2?0xff409067:0xff255330);
                    }
                    if(k==0 && h>=5) { Dot(bx,by-h,wall); Dot(bx,by-h-1,mud); }
                }
            }
        }
    }
}
