using Avalonia;
using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private bool BlendingRegions=>Style=="Blend biomes";
        internal readonly ComboBox RegionPicker=Options("Mountain · broken stone","Mountain · high grass",
            "Swamp · marsh grass","Swamp · reed beds","Desert · rippled sand","Desert · packed sand",
            "Forest · shaded floor","Forest · sunlit clearing","Selected tile · use as ground","Restore local ground",
            "Dark World · Skull Woods","Dark World · mountain ash","Dark World · mire peat",
            "Dark World · ruined paving","Dark World · crystal shale","Volcanic · basalt");
        private const int Local=1,Stone=2,Upland=3,Marsh=4,Reeds=5,Dunes=6,Sand=7,Woods=8,Glade=9,Sample=100;
        private Dictionary<PixelPoint,int> _regionDraft=new();
        private readonly Stack<Dictionary<PixelPoint,int>> _regionUndo=new();
        private HashSet<PixelPoint> _otherSketch;
        private bool _regionErase;
        private uint[][] _regionTiles;

        private void SwitchRegions()
        {
            if((BlendingRegions || Hills || Building) && _otherSketch==null){_otherSketch=_mask;_mask=new();}
            else if(!BlendingRegions && !Hills && !Building && _otherSketch!=null){_mask=_otherSketch;_otherSketch=null;}
        }
        private void RegionSettings()
        {
            RegionPicker.IsVisible=BlendingRegions;
            if(!BlendingRegions)return;
            _shuffle.IsVisible=_density.IsVisible=_amount.IsVisible=_protect.IsVisible=false;
            _note.Text="Change ground between strokes. Edges meet automatically, including earlier blends.";
            _help.Text="Right-drag lifts draft strokes. Restore local ground removes saved blends. Ground stays walkable.";
            ToolTip.SetTip(RegionPicker,"Selected tile uses the first square of your palette brush as a repeating floor texture.");
        }
        private void CommitRegions(bool record=true)
        {
            int pick=RegionPicker.SelectedIndex;
            int kind=pick switch {8=>_w.BrushTile<0?int.MaxValue:Sample+_w.BrushTile,9=>Local,>=10=>pick,_=>pick+2};
            if(_mask.Count>0)
            {
                if(record) _regionUndo.Push(new(_regionDraft));
                foreach(var p in _mask)
                    if(_regionErase)_regionDraft.Remove(p);else _regionDraft[p]=kind;
            }
            _mask.Clear();
        }
        internal void ClearRegions()
        {
            if(_regionDraft.Count!=0){_regionUndo.Push(_regionDraft);_regionDraft=new();}
            Refresh();
        }
        private void UndoRegions()
        {
            if(_regionUndo.TryPop(out var a)){_regionDraft=a;Refresh();}
        }

        // Borrow each texture from its own palette and graphics bank. Never switch
        // the active map's look, and never change the engine's cached source pixels.
        private static Task<uint[][]> LoadRegionTiles()=>GameEngine.Run(()=>{
            uint[] Get(int area,int tile,bool alpha=false)=>Game.Graphics.TilePixels((AreaId)area,tile,alpha);
            var tiles=new[]{Get(3,198),Get(3,52),Get(60,742),Get(51,894),Get(48,1767),Get(48,1710),
                Get(0,4),Get(0,52),Get(0,53),Get(60,748),Get(60,749),Get(48,1710).Reverse().ToArray(),Get(3,201),Get(59,450),
                Get(0x40,52),Get(0x40,1990),Get(0x43,198),Get(0x70,742),Get(0x7c,894),Get(0x5b,2558),
                Get(0x40,225),Get(0x40,226),Get(0x40,218),Get(0x40,53),Get(0x40,198),Get(0x43,52),
                Get(0x43,201),Get(0x6c,54),Get(0x40,2112,true),Get(0x40,2113,true),Get(0x40,2084,true),Get(0x40,2085,true),
                Get(0x40,2115,true),Get(0x40,1960,true),Get(0x40,1961,true),Get(0x40,2109,true),
                Get(0x40,2031,true),Get(0x40,1967,true),Get(0x40,1968,true),Get(0x40,2074,true),
                Get(0x40,1944,true),Get(0x40,2041,true),Get(0x40,2042,true),Get(0x40,2092,true),
                Get(0x40,1955,true),Get(0x40,1981,true),Get(0x40,1982,true),Get(0x40,2396,true),
                Get(44,52),Get(44,527),Get(44,877),Get(44,878),Get(44,884),Get(44,885),
                Get(44,550),Get(44,551),Get(44,552),Get(44,553),Get(44,54),
                Get(44,174),Get(44,175),Get(44,126),Get(44,127),Get(44,176),Get(44,20),Get(44,21),Get(44,168),
                Get(44,137),Get(44,28),Get(44,29),Get(44,118),Get(44,241),Get(44,78),Get(44,79),Get(44,217),
                Get(44,154),Get(44,155),Get(44,156),Get(44,149),
                Get(0x6c,54,true),Get(0x6c,527,true),Get(0x6c,225,true),Get(0x6c,53,true),
                Get(0x6c,877,true),Get(0x6c,878,true),Get(0x6c,884,true),Get(0x6c,885,true),
                Get(0x6c,717),Get(0x6c,52),Get(0x40,53),Get(0x6c,53)};
            var nativeTree=FieldArt.SkullTreeSilhouette(Game.Graphics,0x40);
            for(int t=0;t<20;t++)tiles[28+t]=nativeTree[t];
            return tiles;
        });

        // Fixed map-space variation makes a saved edge independent of the order
        // of the strokes, the current generator seed and the shape of the selection.
        private static int Fleck(int x,int y,int n=0)
        {
            uint a=unchecked((uint)(x*1327217885+y*668265263+n*374761393));
            a=unchecked((a^(a>>13))*1274126177u);
            return (int)((a^(a>>16))&255);
        }
        // Small clusters cut from the original rock face and reed bed. Keep
        // them inside the square so a neighboring texture can always tile.
        private readonly Dictionary<(int,int),uint[]> _accents=new();
        private uint[] RegionAccent(int kind,int variant)
        {
            if(_accents.TryGetValue((kind,variant),out var pixels))return pixels;
            var art=_regionTiles;
            pixels=(uint[])art[kind-Stone].Clone();
            for(int y=1;y<15;y++)for(int x=1;x<15;x++)
            {
                int i=16*y+x,grain=Fleck(x,y,variant);
                int dx=x-6-variant%4,dy=y-7-(variant>>1)%3;
                if(kind==Stone)
                {
                    // Small exposed strata, shaded on the lower lip.
                    int a=Math.Abs(2*dx+dy)+Math.Abs(4*dy);
                    int b=Math.Abs(3*(dx-4))+Math.Abs(5*(dy+4));
                    int r=Math.Min(a-10,b-5);
                    if(r<1)pixels[i]=Tint(pixels[i],art[12][i],dy>0?72:46);
                    else if(r<4)pixels[i]=Shade(pixels[i],dy>=0?75:120);
                    else if(r<9 && grain>230)pixels[i]=Shade(pixels[i],81);
                }
                else if(kind==Marsh)
                {
                    int r=Math.Abs(dx)*2+Math.Abs(3*dy+dx/2);
                    if(r<9+grain%3)pixels[i]=Tint(art[13][i],art[3][i],65);
                    else if(r<13+grain%3)pixels[i]=Tint(pixels[i],art[13][i],40);
                }
                else if(kind==Dunes && Math.Abs(dx)+Math.Abs(dy)<6+grain%2)
                    pixels[i]=Tint(pixels[i],art[5][i],grain<185?39:70);
            }
            return _accents[(kind,variant)]=pixels;
        }
        private uint[] RegionalFloor(int kind,PixelPoint p,int source)
        {
            if(kind==Local || kind>=Sample)
            {
                int tile=kind==Local?source:kind-Sample;
                if(tile<0 || !_w._openPicture.TilePictures.TryGetValue(tile,out var pixels))
                    throw new InvalidOperationException("Choose one tile in the palette first.");
                if(kind>=Sample && (NativeDecoration(tile) || pixels.Any(c=>c>>24!=255)))
                {
                    var local=GroundPixels(source)??GroundPixels(52);
                    if(local==null)throw new InvalidOperationException("Choose the ground tile that lies under the picked tiles.");
                    var part=(uint[])pixels.Clone();
                    for(int i=0;i<256;i++)
                        if(part[i]>>24<128 || NativeDecoration(tile) && part[i]==_atlas.Colors[2][6])part[i]=local[i];
                    return part;
                }
                return pixels;
            }
            var art=_regionTiles;
            int v=Fleck(p.X,p.Y,13);
            if(kind is >=40 and <=45)return ClassicFloor(kind-30,v);
            if(kind is >=10 and <=15)return ShadowFloor(kind,v,false);
            if(kind is >=32 and <=37)return SurfaceArt(kind-20,v%6);
            if((kind==Stone && v<62) || (kind==Marsh && v>184) || (kind==Dunes && v<52))
                return RegionAccent(kind,v%6);
            if(kind==Marsh && v<75)return art[v<35?9:10];
            if(kind==Sand && v<45)return art[11];
            if(kind==Glade && v<48)return art[8];
            if(kind==Woods && v<42 || kind==Upland && v<41)
            {
                var grass=art[7][0];var baseColor=art[kind-Stone][0];
                return art[8].Select(c=>c==grass?baseColor:Shade(baseColor,74)).ToArray();
            }
            return art[kind-Stone];
        }

        private readonly Dictionary<int,bool> _regionGround=new();
        private bool RegionalGround(int tileId)
        {
            if(_regionGround.TryGetValue(tileId,out var available))return available;
            // Some walkable map16s are cloud backdrops, parts of a bridge,
            // or filler inside scenery. Only extend a brush across known floors
            // and same-matte ground variants. Check all four collision quadrants.

            var types=_w._project.TypesOf(_w._project.Map(_w._open.Id));
            bool Floor(int id)
            {
                if(!_w._openPicture.TilePictures.TryGetValue(id,out var tile))return false;
                if(id>=BookMap.OwnBase)
                    return (types?.ElementAtOrDefault(id-BookMap.OwnBase)??0)==0 && tile.All(c=>c>>24==255);
                if(id<0 || id>=_w._tiles.Count || !_w._tiles.Types(id).All(t=>t is 0 or 0x40 or 0x48 or 0x4a or 0x4b))return false;
                if(id is 1990 or 52 or 53 or 113 or 198 or 450 or 742 or 748 or 749 or 894 or 1710 or 1767)return true;
                if(!_ground.Contains(id))return false;
                if(id==_base)return true;
                if(!_w._openPicture.TilePictures.TryGetValue(_base,out var home))return false;
                int same=0;
                for(int i=0;i<256;i++)
                    if(((i&15) is 0 or 15 || (i>>4) is 0 or 15) && tile[i]==home[i])same++;
                return same>=50;
            }
            return _regionGround[tileId]=Floor(tileId);
        }

        private void PaintRegions(Dictionary<PixelPoint,int> sketch=null)
        {
            if(_propsOnMap==null)FindProps();
            var map=SourceMap;
            // Only the walkable floor changes. Event records and the upper layer stay untouched.
            var locked=_propsOnMap.Where(a=>!a.Cells.Any(p=>_known.GetValueOrDefault(p)?.Terrain=="wild:tree"))
                .SelectMany(a=>a.Cells).ToHashSet();
            var owners=new int[_height,_width];
            var attachments=new HashSet<PixelPoint>();
            var paths=_known.Where(k=>k.Value.Terrain=="auto:path" || OnHill(k.Value) && k.Value.Ramp).Select(k=>k.Key).ToHashSet();
            var trail=new Contour((x,y)=>paths.Contains(new(x,y)),true);
            var pool=new Contour((x,y)=>_known.GetValueOrDefault(new(x,y)) is {Terrain:"dark:pool"} m && !IsLava(m),true);
            var lava=new Contour((x,y)=>IsLava(_known.GetValueOrDefault(new(x,y))),true);
            var top=SourceTop;
            var changed=new HashSet<PixelPoint>();
            for(int y=0;y<_height;y++)for(int x=0;x<_width;x++)
            {
                var p=new PixelPoint(x,y);
                var mark=_known.GetValueOrDefault(p);
                int old=mark?.Biome>0?RegionIdentity(mark.Biome,mark.ClassicDark):Local;
                if(CanResurface(p,mark,map[y,x],top[y,x]))attachments.Add(p);
                else
                {
                    if(locked.Contains(p))continue;
                    // Plain ground at a tunnel mouth still has a passage record.
                    if(mark==null || mark is {Terrain:null,Crossing:{Tunnel:true}})
                    {
                        if(!RegionalGround(map[y,x]))continue;
                    }
                    else if(mark.Terrain is not ("wild:tree" or "wild:plant" or "wild:soil" or "auto:hill"))continue;
                }
                int next=(sketch??_regionDraft).TryGetValue(p,out int wanted)?RegionIdentity(wanted,ClassicDark):old;
                owners[y,x]=next;
                if(old!=next)changed.Add(p);
            }
            var dirty=new HashSet<PixelPoint>();
            foreach(var p in changed)for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                if((uint)(p.X+i)<_width && (uint)(p.Y+j)<_height && owners[p.Y+j,p.X+i]>0)
                    dirty.Add(new(p.X+i,p.Y+j));
            int At(int x,int y)=>owners[Math.Clamp(y,0,_height-1),Math.Clamp(x,0,_width-1)];
            var neighbors=new int[9];
            var inks=new uint[9][];
            var fixedEdge=new bool[9];
            var recolor=new Dictionary<PixelPoint,Hill>();
            foreach(var p in dirty.OrderBy(p=>p.Y).ThenBy(p=>p.X))
            {
                if(sketch!=null && !sketch.ContainsKey(p) && _known.GetValueOrDefault(p)?.Biome is not >0)continue;
                int current=At(p.X,p.Y);
                var m=_known.GetValueOrDefault(p);
                bool raised=m?.Terrain is "wild:tree" or "wild:plant";
                int old=OnHill(m)?m.HillBase-1:raised?m.Under:map[p.Y,p.X];
                bool attached=attachments.Contains(p);
                int source=attached?SourceFloor(m,old):m?.Biome>0?m.GroundSource:old;
                if(source<0)continue;
                bool uniform=true;
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                {
                    int other=At(p.X+i,p.Y+j);
                    fixedEdge[(j+1)*3+i+1]=other==0;
                    if(other==0)other=Local;
                    neighbors[(j+1)*3+i+1]=other;
                    if(other!=current)uniform=false;
                }
                if(uniform && current==Local && !(m?.Biome>0))continue;
                uint[] Texture(int k)=>RegionalFloor(k,p,source);
                var ground=Texture(current);
                if(!uniform)
                {
                    for(int n=0;n<9;n++)
                    {
                        int prev=Array.IndexOf(neighbors,neighbors[n],0,n);
                        inks[n]=prev<0?Texture(neighbors[n]):inks[prev];
                    }
                    ground=RegionEdge(p,neighbors,inks,fixedEdge,Studio?Dial("Blending"):68);
                }
                bool back=current==Local && ground.AsSpan().SequenceEqual(Texture(Local));
                int id=back?source:Variant(ground);
                bool classic=current is >=40 and <=45;
                int code=back?0:classic?current-30:current, origin=back?0:source;
                if(attached)
                {
                    Resurface(p,m,id,code,origin,ground,paths,trail,IsLava(m)?lava:pool);
                    if(Output.TryGetValue(p,out var surface))Output[p]=surface with {ClassicDark=classic};
                    continue;
                }
                if(id==old && (m?.Biome??0)==code && (m?.ClassicDark??false)==classic)continue;
                if(OnHill(m))
                {
                    Output[p]=m with {HillBase=id+1,Biome=code,ClassicDark=classic,GroundSource=origin};
                    recolor[p]=Elevation(m);
                }
                else if(raised)
                {
                    bool solid=m.Tile!=m.Under;
                    var next=m with {Tile=solid?Variant(ground,1):id,Under=id,Biome=code,ClassicDark=classic,GroundSource=origin,RefineBase=0};
                    if(m.Plant==Seam && top[p.Y,p.X]==m.Detail)
                        next=next with {Detail=Canopy[p]=Variant(Outcrop(p,next,ground))};
                    Output[p]=next;
                }
                else Output[p]=new(id,0,back && source<BookMap.OwnBase?null:"wild:soil",Biome:code,ClassicDark:classic,GroundSource:origin);
            }
            if(recolor.Count>0)PaintHills(recolor);
        }

        // Quadratic weights have the same value and slope on both sides of
        // every tile boundary. Accumulate by material before picking the two
        // strongest, so the same operation also resolves three/four-way joins.
        private static double Weight(int d,double u)=>d switch {
            0=>.5*(1-u)*(1-u),1=>.5+u-u*u,_=>.5*u*u};
        private static uint[] RegionEdge(PixelPoint p,int[] ids,uint[][] inks,bool[] fixedEdge,int blend=68)
        {
            var tile=new uint[256];
            Span<int> slot=stackalloc int[9];
            Span<double> votes=stackalloc double[9];
            for(int n=0;n<9;n++)slot[n]=Array.IndexOf(ids,ids[n]);
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                int wx=p.X*16+x,wy=p.Y*16+y,pos=y*16+x;
                votes.Clear();
                double u=(x+.5)/16,v=(y+.5)/16;
                for(int j=0;j<3;j++)for(int i=0;i<3;i++)
                    votes[slot[3*j+i]]+=Weight(i,u)*Weight(j,v)*(fixedEdge[3*j+i]?1.85:1);
                int a=-1,b=-1;
                for(int k=0;k<9;k++)
                {
                    if(slot[k]!=k)continue;
                    if(a<0 || votes[k]>votes[a]){b=a;a=k;}
                    else if(b<0 || votes[k]>votes[b])b=k;
                }
                if(b<0 || votes[a]-votes[b]>.68){tile[pos]=inks[a][pos];continue;}
                // Perturb the seam in world pixels, independent of which side
                // was painted first. Avoid gradients that blur the pixel art.
                int lo=Math.Min(ids[a],ids[b]),hi=Math.Max(ids[a],ids[b]);
                int grain=Fleck(wx,wy,5),clump=Fleck(wx>>1,wy>>1,9);
                double ripple=.63*Math.Sin(wx*.48+wy*.29)+.44*Math.Sin(wx*.26-wy*.56)
                    +(clump-128)*.003+(grain-128)*.0016;
                double d=(votes[a]-votes[b])*8.5+(ids[a]==lo?ripple:-ripple);
                if(blend!=68)d*=Math.Pow(2,(68-blend)*.019);
                if(d<0){(a,b)=(b,a);d=-d;}
                int k1=ids[a];
                uint c=inks[a][pos],other=inks[b][pos];
                // Both sides must agree on one lip even when they are from the
                // same family (e.g. broken stone meeting gravel or shale).
                static int Family(int k)=>(k is >=40 and <=45?k-30:k) switch {
                    Stone or 11 or 13 or 14 or 15 or 34 or 35=>3,Marsh or Reeds or 12 or 37=>2,Dunes or Sand or 36=>1,_=>0};
                int edge=Family(lo)>Family(hi)?lo:hi;
                int family=Family(edge);
                bool inner=k1==edge;
                int grain2=Fleck((wx+1)>>1,(wy+1)>>1,14);
                if(c==other){tile[pos]=c;continue;}
                if(family==3)
                {
                    if(inner && d<1.1)c=Shade(c,57);
                    else if(inner && d<2.15)c=Shade(c,80);
                    else if(inner && d<3.45 && clump>55)c=Shade(c,123);
                    else if(!inner && d<1.1)c=Tint(c,other,45);
                    else if(!inner && d<4.3 && grain2>222)c=Shade(other,grain>89?96:73);
                }
                else if(family==2)
                {
                    if(inner && d<1.15)c=Shade(c,72);
                    else if(inner && d<2.45)c=Tint(c,other,25);
                    else if(!inner && d<1.4)c=Tint(c,other,48);
                    else if(d<3.8 && grain2>214)c=Tint(c,other,grain>130?37:68);
                }
                else if(family==1)
                {
                    if(d<.92)c=Tint(c,other,inner?28:54);
                    else if(!inner && d<2.25)c=Tint(c,other,33);
                    else if(!inner && d<4.5 && grain>202)c=Tint(c,other,51);
                    else if(inner && d<1.75)c=Shade(c,112);
                }
                else
                {
                    if(inner && d<1.3)c=Shade(c,82);
                    else if(!inner && d<1.35)c=Tint(c,other,55);
                    else if(d<3.7 && grain2>212)c=Tint(c,other,55);
                }
                tile[pos]=c;
            }
            return tile;
        }
    }
}
