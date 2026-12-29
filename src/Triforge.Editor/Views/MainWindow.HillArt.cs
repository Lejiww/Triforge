using Avalonia;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Shade the foot of a plant into the local turf and brighten its
        // exposed leaves. Always copy the reusable native plant sample.
        private uint[] HillPlant(uint[] source,Engine.DecorBook.Mark ground,bool trunk,bool baseRow)
        {
            if(!OnHill(ground))return source;
            var px=(uint[])source.Clone();
            uint moss=Shade(_atlas.Colors[2][6],58);
            for(int i=0;i<256;i++)
            {
                if(source[i]==0)continue;
                int y=i/16;
                px[i]=baseRow && y>9 || trunk && y>12?Tint(source[i],moss,17):
                    Tint(source[i],0xff93dfd1,ground.Rise*3);
                if((baseRow || trunk) && y<15 && i%16<15 && source[i+17]==0 && y>=7)px[i+17]=moss;
            }
            return px;
        }

        private void HangingRoots(uint[] piece,uint[] tree,int column,int variant)
        {
            // Anchor each root at the last opaque row of the source trunk.
            int dir=column==1?-1:1,at=-1;
            for(int i=0;i<16;i++)
            {
                int x=column==1?15-i:i;
                if(tree[63*64+column*16+x]!=0){at=x;break;}
            }
            if(at<0)return;
            uint bark=_atlas.Colors[2][7];
            void Root(int x,int y,bool fork)
            {
                if(x<1 || x>14 || y>15)return;
                piece[y*16+x+1]=Shade(bark,35);
                piece[y*16+x]=Shade(bark,fork?55:72);
                if(!fork)piece[y*16+x-1]=Shade(bark,109);
            }
            for(int j=0;j<12+variant;j++)
            {
                int x=Math.Clamp(at+dir*(j/2+(j/3)%2),1,14);
                Root(x,j,j>7);
                if(j>=4 && j<=10)Root(x+dir*(j-4),j-1,true);
            }
        }

        // Distances to the three nested outlines share world coordinates.
        // Where two outlines coincide, merge their faces into one tall bluff.
        private void RenderHill(PixelPoint p,Hill h,uint[] ground,HillTile tile,Contour[] layers,
            Contour ramps,bool rooted,bool protectedFoot)
        {
            uint soil=_atlas.Colors[2][7];
            uint[] rock=[0xff202329,Shade(soil,35),Shade(soil,45),Shade(soil,55),Shade(soil,66),
                Shade(soil,77),Shade(soil,88),soil,Shade(soil,116),Shade(soil,135)];
            var path=FieldTile(198);
            var rim=layers[h.Level-1];
            bool inside=!h.Ramp && rim.Sample(p.X*16+8,p.Y*16+8).d>54 &&
                (h.Level==3 || layers[h.Level].Sample(p.X*16+8,p.Y*16+8).d< -20);
            for(int j=0;j<16;j++)for(int i=0;i<16;i++)
            {
                int k=j*16+i,x=p.X*16+i,y=p.Y*16+j;
                int level=h.Level;
                // Follow the blended ground at this pixel. A single corner
                // sample shifts the entire 16 x 16 patch at a biome boundary.
                uint sun=Tint(ground[k],0xff8bdebd,33);
                uint moss=Shade(ground[k],65),sod=Shade(ground[k],84);
                uint grass=level==1?ground[k]:Tint(ground[k],sun,level==2?14:29);
                if(inside){tile.Pixels[k]=grass;continue;}
                var (d,nx,ny)=rim.Sample(x,y);
                double rise=1;
                for(int l=0;l<level-1;l++)
                    rise+=Math.Clamp(1-(layers[l].Sample(x,y).d-d)/19,0,1);
                double grain=.43*Math.Sin(x*.38+y*.21)+.29*Math.Cos(y*.44-x*.29);
                double ripple=.72*Math.Sin(x*.131+y*.052)+.46*Math.Cos(y*.176-x*.083);
                // Front faces show the full drop. Back rims are foreshortened.
                double toe=3.3+ripple*.48;
                double lip=15+ny*6+(rise-1)*(7+ny*3.7)+ripple;
                double z=d-toe,span=lip-toe,depth=lip-d;
                bool crossing=h.Ramp && !rooted;
                bool wall=z>=-2.2 && depth>=-1.2 && !crossing && !protectedFoot;
                if((i&7)==4 && (j&7)==4 && wall)tile.Surface|=1<<(4*((i>>3)+2*(j>>3)));
                // The smoothed upper rim retreats behind its map cell near a
                // bend. Draw the lower shelf through that gap. Its collision
                // and the ramp probes remain independent of this overlap.
                while(level>1 && z<0 && !crossing)
                {
                    level--;
                    (d,nx,ny)=layers[level-1].Sample(x,y);
                    rise=level==1?1:1+Math.Clamp(1-(layers[0].Sample(x,y).d-d)/19,0,1);
                    lip=15+ny*6+(rise-1)*(7+ny*3.7)+ripple;
                    z=d-toe;span=lip-toe;depth=lip-d;
                    grass=level==1?ground[k]:Tint(ground[k],sun,14);
                }
                double t=z/span;
                int light=(int)Math.Round(1.6*ny-.97*nx);
                double layer=(z+grain+.65*Math.Sin(.164*x+.058*y))/Math.Max(7,span/rise);
                double band=layer-Math.Floor(layer);
                int tone=band<.11?2:band<.29?3:band<.39?4:band<.48?2:band<.74?4:5;
                double cut=Math.Abs(Math.Sin(x*.126+y*.041+.52*Math.Sin(.213*y+.06*x)+.36*Math.Cos(.051*x)));
                if(cut<.105 && depth>4)tone-=2;
                else if(cut<.23 && depth>5)tone++;
                if(grain>.4)tone++;
                if(grain<-.41)tone--;
                if(t<.22)tone--;
                uint c;
                if(z< -1.15+grain)c=level<3 || rise>1.5?ground[k]:Tint(ground[k],sun,14);
                else if(z<0)c=ny<0?moss:sod;
                else if(z<1.35)c=rock[0];
                else if(depth>4.3+grain)c=rock[Math.Clamp(tone+light,1,7)];
                else if(depth>3.1+grain)c=rock[Math.Clamp(2+light,1,5)];
                else if(depth>1.1+grain)c=rock[Math.Clamp(6+light,3,8)];
                else if(depth>-.4+grain)c=rock[Math.Clamp(5+light,2,7)];
                else if(depth> -2.1+grain)c=moss;
                else if(depth> -3.5+grain)c=sod;
                else if(depth> -4.6+grain && ny>.17)c=sun;
                else c=grass;

                // Use the same clearance for the artwork and the four foot
                // probes. A ramp is open even where it rounds a corner.
                if(crossing && h.Trail && depth< -1.5)
                {
                    c=RoadInk(x,y,ramps.Sample(x,y).d,grass);
                }
                else if(crossing && depth> -8)
                {
                    tile.Landing=true;
                    // Measure the shoulders part-way up the slope so that
                    // the open foot of a trail never gets a transverse curb.
                    double inset=Math.Clamp(10-d,0,10);
                    double side=Math.Max(ramps.Sample(x,y).d,
                        ramps.Sample(x-(int)Math.Round(nx*inset),y-(int)Math.Round(ny*inset)).d);
                    double run=Math.Clamp(t,0,1);
                    double shoulder=side-1.5-3.7*Math.Sin(run*Math.PI)+grain+.48*ripple;
                    double outer=ramps.Sample(x,y).d;
                    double fade=h.Trail && outer>d+2?10:d+.45+grain+.6*Math.Sin(.4*x-.31*y);
                    if(!h.Trail)fade=Math.Min(fade,depth+5.4+grain*1.2+Math.Min(1.4,side*.14));
                    double trim=Math.Min(shoulder,fade);
                    int grit=Fleck(x>>1,y,73);
                    double line=Math.Sin(depth*1.14+.45*Math.Sin(x*.25+y*.18)+grain);
                    int shade=(int)(79+run*32)+(line>.72?7:line<-.88?-7:0);
                    var dirt=Tint(Shade(path[k],shade),soil,21);
                    if(grit<8)dirt=Shade(dirt,84);
                    if(grit>247)dirt=Shade(dirt,113);
                    if(trim>2.7)c=dirt;
                    else if(shoulder<fade && z>1 && depth>1)
                    {
                        if(trim>1.6)c=rock[3];
                        else if(trim>.3)c=rock[6+Math.Clamp(light,-1,1)];
                        else if(trim>-.8)c=rock[1];
                    }
                    else c=trim>1.6?Shade(dirt,88):trim>.65?Tint(dirt,grass,44):trim>0?Shade(grass,90):grass;
                }
                else if(z>0 && depth>=-.6)
                    tile.Face[k]=(byte)(ny>.15?2:1);
                if(!crossing && level<3 && depth< -1)
                {
                    var (above,ax,ay)=layers[level].Sample(x,y);
                    double edge=above+3.1+2.4*ay+1.35*ax+grain;
                    if(edge>0)c=Shade(c,edge>3?76:edge>1.5?84:92);
                }
                tile.Pixels[k]=c;
            }
        }

        // A strand is rooted at the actual lip and grows down the screen
        // across tile boundaries. No decoration changes collision or Y order.
        private void Drapes(Dictionary<PixelPoint,HillTile> faces,Func<int,int,Hill> at)
        {
            uint green=_atlas.Colors[2][6];
            uint outline=Shade(green,39),stem=Shade(green,60),leaf=Shade(green,91);
            uint light=Tint(green,0xff89e3bb,45);
            static int Index(int x,int y)=>(y&15)*16+(x&15);
            int Face(int x,int y)=>faces.TryGetValue(new(x>>4,y>>4),out var tile)?tile.Face[Index(x,y)]:0;
            void Put(int x,int y,uint c)
            {
                if(!faces.TryGetValue(new(x>>4,y>>4),out var f))return;
                var h=at(x>>4,y>>4);
                if(h.Level==0 || h.Ramp || h.Ivy<0)return;
                f.Pixels[Index(x,y)]=c;
            }
            void Leaf(int x,int y,int dir)
            {
                for(int j=0;j<4;j++)for(int i=0;i<4;i++)
                {
                    if((j==0 || j==3) && (i==0 || i==3))continue;
                    Put(x+dir*(i+1),y+j,j==3 || i==3?outline:j==0?light:i==0?stem:leaf);
                }
            }
            foreach(var (p,tile) in faces)
            {
                var h=at(p.X,p.Y);
                if(h.Level==0 || h.Ivy<0 || h.Ramp)continue;
                for(int i=0;i<16;i++)
                {
                    int x=p.X*16+i;
                    if(x%5!=Fleck(x/5,13,47)%5)continue;
                    for(int j=0;j<16;j++)
                    {
                        int y=p.Y*16+j;
                        if(tile.Face[j*16+i]==0 || Face(x,y-1)>0)continue;
                        if(tile.Face[j*16+i]!=2 && h.Ivy==0)continue;
                        int seed=Fleck(x,y,29);
                        if(h.Ivy==0 && (Fleck(x/33,y/24,58)>67 || seed>140))continue;
                        if(h.Ivy>0 && (Fleck(x/23,y/19,67)>196 || seed>196))continue;
                        int reach=0;
                        while(reach<34 && Face(x,y+reach)>0)reach++;
                        if(reach<5)continue;
                        int length=Math.Min(reach+1,4+seed%Math.Max(5,reach));
                        int prev=x;
                        for(int v=-2;v<length;v++)
                        {
                            int xx=x+(int)Math.Round(1.15*Math.Sin(.36*v+.17*seed));
                            if(v>=2 && Face(xx,y+v)==0)break;
                            Put(xx+2,y+v+1,outline);
                            Put(prev,y+v,outline);Put(xx+1,y+v,outline);Put(xx,y+v,stem);
                            if((v+seed)%5==0 && v+2<length)Leaf(xx,y+v,(v+seed)%10==0?1:-1);
                            prev=xx;
                        }
                    }
                }
            }
        }
    }
}
