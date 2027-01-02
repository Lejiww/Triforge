using Avalonia;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Read pixels from the active project's own map16 graphics. Nothing from the
        // game's tile sheets is bundled with the tools.
        private readonly Dictionary<int,uint[]> _fieldTiles=new();
        private uint[] FieldTile(int id)
        {
            if(_w._openPicture.TilePictures.TryGetValue(id,out var available))return available;
            if(_fieldTiles.TryGetValue(id,out var cached))return cached;
            var px=new uint[256];
            if(id>=_w._tiles.Count)throw new InvalidOperationException("A tile this brush needs is missing on this map.");
            for(int q=0;q<4;q++)
            {
                int word=_w._tiles.Square(id,q);
                var pattern=_atlas.Squares[word&511];
                var palette=_atlas.Colors[(word>>10)&7];
                for(int i=0;i<64;i++)
                {
                    int source=i^((word&0x4000)!=0?7:0)^((word&0x8000)!=0?56:0);
                    px[((q>>1)*8+i/8)*16+(q&1)*8+i%8]=palette[pattern[source]];
                }
            }
            return _fieldTiles[id]=px;
        }
        private static uint Tint(uint a,uint b,int amount)
        {
            // Stay on the 5-bit colour steps used by the source palettes.
            uint C(int s)
            {
                int n=((int)(a>>s&255)*(100-amount)+(int)(b>>s&255)*amount+50)/100;
                return (uint)(n&248|n>>5)<<s;
            }
            return 0xff000000|C(0)|C(8)|C(16);
        }

        private static (int w,int h) TreeSize(int tree)=>tree==2?(6,7):(4,5);
        internal uint SourceGrass=>FieldTile(52)[0];
        private uint[] _sourceTree;
        private uint[] SourceTree()
        {
            if(_sourceTree!=null)return _sourceTree;
            // The editor's grouped stamp also gives the right stump and shadow
            // when an area supplies its own arrangement for this tree.
            var tiles=_trees.FirstOrDefault(t=>t.GetLength(1)==4 && t.GetLength(0)==5 && t[0,0]==174)
                ??new int[,]{{174,175,126,127},{176,20,21,168},{137,28,29,118},{241,78,79,217},{154,155,156,149}};
            var full=new uint[64*80];
            uint field=FieldTile(52)[0];
            for(int j=0;j<5;j++)for(int i=0;i<4;i++)
            {
                if(tiles[j,i]<0)continue;
                var tile=FieldTile(tiles[j,i]);
                for(int k=0;k<256;k++)
                    if(tile[k]!=field)full[(16*j+k/16)*64+i*16+k%16]=tile[k];
            }
            return _sourceTree=full;
        }
        // Keep the unmodified woodland stamp available alongside the
        // same birch, cherry and oak artwork used by both generators.
        internal uint[] WildTree(int type,int variant)=>type==3?
            (uint[])SourceTree().Clone():RegionalTree(type+1,variant,type==2);

        private readonly Dictionary<(int,int),uint[]> _foliage=new();
        private uint[] Flora(int type,int v)
        {
            if(_foliage.TryGetValue((type,v),out var cached))return cached;
            var px=new uint[256];
            uint field=FieldTile(52)[0];
            var plant=_atlas.Colors[5];
            var wood=_atlas.Colors[4];
            var green=_atlas.Colors[2];
            void Piece(int id,int x0,int y0,int w,int h,int left,int top,Func<uint,uint> map=null,bool flip=false)
            {
                var tile=FieldTile(id);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    if((uint)(x+left)>=16 || (uint)(y+top)>=16)continue;
                    uint c=tile[(y+y0)*16+x0+(flip?w-1-x:x)];
                    if(c!=field && c!=0)px[(y+top)*16+x+left]=map==null?c:map(c);
                }
            }
            switch(type)
            {
                case 4:Piece(54,0,0,16,16,0,0);break;
                case 5:
                    Piece(v%3==0?225:226,0,0,16,16,0,0,
                        c=>v==4 && c==plant[4]?Tint(green[14],green[8],70):c, v%2==1);
                    break;
                case 6:Piece(v%3==0?218:v%3==1?113:53,0,0,16,16,0,0);break;
                case 7:
                    // A chain of the field's two-leaf tufts, joined through their stems.
                    for(int y=0;y<14;y++)
                    {
                        int x=7+((y+v)/4%2);
                        px[y*16+x]=wood[15];
                        if(y%4==0)Piece(53,1,9,6,5,y%8==0?x-5:x,y,c=>c==green[5]?wood[13]:c,y%8!=0);
                    }
                    break;
                case 8:
                    Piece(54,0,7,16,7,0,6,c=>c==green[1]?green[5]:wood[14],v%2==1);
                    Piece(53,0,8,16,8,0,1);
                    break;
                case 9:Piece(527,0,0,16,16,0,0);break;
                case 10:
                    // Flatten the native little round rock into a floating leaf,
                    // with the flower taken from the meadow.
                    var round=FieldTile(527);
                    for(int y=0;y<10;y++)for(int x=0;x<16;x++)
                    {
                        uint c=round[y*16/10*16+x];
                        if(c==field || x>7 && Math.Abs(y-4)*4<x-7)continue;
                        px[(y+4)*16+x]=c==plant[1]?plant[1]:c==plant[4]?green[6]:c==plant[3]?wood[14]:wood[15];
                    }
                    if(v==1 || v==3)Piece(226,0,0,8,8,3,0);
                    break;
                case 11:
                    Piece(218,0,0,16,16,0,0);
                    for(int i=0;i<3;i++)
                    {
                        int x=4+i*4,top=1+(i+v*2)%4;
                        for(int y=top;y<13;y++)px[y*16+x]=wood[15];
                        for(int y=top;y<top+4;y++){px[y*16+x]=wood[10];px[y*16+x+1]=wood[11];}
                    }
                    break;
            }
            return _foliage[(type,v)]=px;
        }

        private readonly Dictionary<(int,int),uint[]> _skins=new();
        private uint[] SurfaceArt(int kind,int v)
        {
            if(_skins.TryGetValue((kind,v),out var found))return found;
            if(kind==0)return FieldTile(52);
            var dirt=FieldTile(v%3==0?171:198);
            var baseDirt=FieldTile(198);
            var chips=FieldTile(171);
            uint field=FieldTile(52)[0],loam=baseDirt[0];
            uint[] result=new uint[256];
            var earth=_atlas.Colors[2];
            var rock=_atlas.Colors[5];
            for(int i=0;i<256;i++)
            {
                int j=i^(v%2==0?0:15)^(v>=3?240:0);
                uint c=dirt[j];
                result[i]=kind switch {
                    12=>Tint(field,c,c==loam?37:69),
                    13=>c,
                    14 or 15=>Tint(c,rock[2],kind==14?49:31),
                    16=>Tint(c,earth[12],65),
                    _=>Tint(c,earth[2],53)};
            }
            if(kind is 14 or 15)
            {
                // Offset the small stone already drawn into the earth tile.
                int count=kind==14?2:1;
                for(int n=0;n<count;n++)
                    for(int j=7;j<16;j++)for(int i=8;i<16;i++)
                    {
                        uint c=chips[16*j+i];if(c==loam)continue;
                        int x=(i+3*v+7*n)&15,y=(j+v*5+n*6)&15;
                        result[y*16+x]=Tint(c,rock[2],kind==14?38:21);
                    }
            }
            return _skins[(kind,v)]=result;
        }
        private uint[] GroundArt(PixelPoint p,int kind,Dictionary<PixelPoint,int> map,int variant)
        {
            var tile=new uint[256];
            int Get(int x,int y)=>map.GetValueOrDefault(new(p.X+x,p.Y+y),0);
            int[] around=[Get(-1,-1),Get(0,-1),Get(1,-1),Get(-1,0),kind,Get(1,0),Get(-1,1),Get(0,1),Get(1,1)];
            if(around.All(t=>t==kind))return SurfaceArt(kind,variant);
            Span<double> weights=stackalloc double[7];
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                weights.Clear();
                int wx=p.X*16+x,wy=p.Y*16+y;
                double u=(x-7.5)/16,v=(y-7.5)/16;
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                {
                    double a=Math.Max(0,1.12-Math.Abs(u-i)),b=Math.Max(0,1.12-Math.Abs(v-j));
                    int q=around[4+3*j+i];
                    weights[q==0?0:q-11]+=a*b;
                }
                double rough=(Region(wx*.124,wy*.124,734)-.5)*.32;
                weights[0]+=rough+.052;
                int top=0;double next=0;
                for(int j=1;j<7;j++)
                {
                    if(weights[j]<=0)continue;
                    weights[j]+=rough*(j%2==0?.38:-.3);
                    if(weights[j]>weights[top]){next=Math.Max(next,weights[top]);top=j;}
                    else next=Math.Max(next,weights[j]);
                }
                int k=top==0?0:top+11;
                double contrast=weights[top]-next;
                uint color=SurfaceArt(k,variant)[16*y+x];
                if(contrast<.113 && k==0)color=_atlas.Colors[2][5];
                if(contrast<.067 && k>0)color=_atlas.Colors[2][4];
                tile[y*16+x]=color;
            }
            return tile;
        }
    }
}
