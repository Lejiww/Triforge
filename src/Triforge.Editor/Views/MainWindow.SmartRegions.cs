using Avalonia;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // The native section is a small reference pattern. A drag preserves
        // its caps and central features, repeating only the interchangeable
        // panels between them. No generated art is bundled with the editor.
        private sealed record SmartSpec(bool X,bool Y,int Left,int Right,int Center,int Top,int Bottom,int Collision);
        private static bool IsSmartPiece(int kind)=>RegionPart(kind)?.Mode is "smart" or "smartground" or "cloud" or "pit";
        private static bool IsSmartGround(int kind)=>RegionPart(kind)?.Mode is "smartground" or "cloud" or "pit";

        private static string SmartHint(RegionalPart r)
        {
            if(r.Mode=="cloud")return "Draw clouds; their edges join. Link falls where there is sky. Erase to get the ground back.";
            if(r.Mode=="pit")return "Draw open sky or a chasm. Link falls here. Right-drag brings the ground back.";
            var spec=r.Smart;
            if(spec.X && spec.Y)return "Drag a rectangle: the piece grows in both directions. Right-drag takes parts away.";
            if(spec.X)return "Drag sideways to make it longer. Its ends and its doorway stay whole. Right-drag takes parts away.";
            if(spec.Y)return "Drag up or down to make it longer or shorter. Its ends stay whole.";
            return "Click to put it down. Right-drag takes parts away. Add the door that leads inside as an event.";
        }

        private static int AxisSize(int drawn,int original,bool grow,int start,int end,int center)
        {
            if(!grow || drawn==1)return original;
            int minimum=start+end+(center==0?1:center+2);
            return Math.Max(minimum,drawn);
        }

        private static int AxisPanel(int t,int total,int original,int start,int end,int center)
        {
            if(total==original)return t;
            if(t<start)return t;
            if(t>=total-end)return original-(total-t);
            if(center==0)return start+(t-start)%Math.Max(1,original-start-end);
            int target=(total-center)/2,source=(original-center)/2;
            if(t>=target && t<target+center)return source+t-target;
            if(t<target)return start+(t-start)%Math.Max(1,source-start);
            int span=Math.Max(1,original-end-source-center);
            return original-end-1-(total-end-1-t)%span;
        }

        private static Dictionary<PixelPoint,int> SmartLayout(int kind,HashSet<PixelPoint> cells)
        {
            var r=RegionPart(kind);var s=r.Smart;
            if(cells.Count==0)return [];
            int l=cells.Min(p=>p.X),t=cells.Min(p=>p.Y);
            int w=AxisSize(cells.Max(p=>p.X)-l+1,r.W,s.X,s.Left,s.Right,s.Center);
            if(s.Center>0 || r.Name=="Smart Hera upper storey")w=Math.Max(r.W,w);
            int h=AxisSize(cells.Max(p=>p.Y)-t+1,r.H,s.Y,s.Top,s.Bottom,0);
            var result=new Dictionary<PixelPoint,int>();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int px=s.X?SmartWidthPanel(r,x,w):x;
                int py=s.Y?AxisPanel(y,h,r.H,s.Top,s.Bottom,0):y;
                result[new(l+x,t+y)]=1+py*r.W+px;
            }
            return result;
        }

        private static int SmartWidthPanel(RegionalPart r,int x,int width)
        {
            var s=r.Smart;
            // Preserve full carved columns and turrets. Insert complete
            // native motifs between the original panels, instead of slicing
            // pillars into half pieces when the desired width is odd.
            if(width>r.W && r.Name is ("Smart Eastern Palace frontage" or "Smart Tower of Hera frontage" or "Smart Hera upper storey"))
            {
                int extra=width-r.W,left=extra/2,right=extra-left;
                int a=r.Name=="Smart Eastern Palace frontage"?3:r.Name=="Smart Hera upper storey"?5:6;
                int b=r.Name=="Smart Eastern Palace frontage"?11:r.Name=="Smart Hera upper storey"?r.W-5:9;
                bool eastern=r.Name=="Smart Eastern Palace frontage";
                if(x<a)return x;
                if(x<a+left)return eastern?((x-a)<left/3*3?3+(x-a)%3:3):a;
                x-=left;
                if(x<b)return x;
                if(x<b+right)
                {
                    int n=x-b,whole=right/3*3;
                    return eastern?(n<whole?9+n%3:11):b-1;
                }
                return x-right;
            }
            return AxisPanel(x,width,r.W,s.Left,s.Right,s.Center);
        }

        private bool NativeHazard(int id)
        {
            if(id<0 || id>=_w._tiles.Count)return false;
            return _w._tiles.Types(id).All(t=>t is 0x08 or 0x09 or 0x20 or 0xb0 or 0xb1 or 0xb2 or 0xb3);
        }

        private static int SmartBehavior(PartCell cell)
        {
            var r=RegionPart(cell.Kind);
            if(r.Mode is "pit" or "cloud")return 0x20;
            int x=Math.Max(0,cell.Panel-1)%r.W,y=Math.Max(0,cell.Panel-1)/r.W;
            return r.Smart.Collision switch
            {
                1=>0x1d, // stairs / mountain ladder
                2=>y==1?0:1, // bridge deck between the rails
                3=>x==1?0x1d:1, // temple stair bounded by stone rails
                4=>x==r.W/2 && y>=3?0x1d:1, // central Hera stair, exterior walls elsewhere
                5=>y==r.H-1?0:1, // non-triggering decorative medallion dais
                6=>0x08, // deep water, not a walkable picture
                7=>0x09,
                8=>x==r.W/2 && y>=2?0x1d:y<4 || x==0 || x==r.W-1?1:0,
                9=>x is 1 or 2 && y==r.H-1?0:1,
                // Palace of Darkness: the entrance opening has a central native stair.
                10=>x==6 && y>=6?(y==r.H-1?0:0x1d):1,
                // Mire shrine: keep the walkable courtyard and approach, not its idol or rim.
                11=>x is 3 or 4 && y is 0 or 7 || x>0 && x<r.W-1 && y>0 && y<r.H-1 && !(x is 3 or 4 && y is 3 or 4)?0:1,
                _=>r.Solid?1:0
            };
        }

        private uint[] CloudBank(RegionalPart r,int kind,Func<int,int,PartCell> at)
        {
            bool n=at(0,-1).Kind==kind,s=at(0,1).Kind==kind,l=at(-1,0).Kind==kind,e=at(1,0).Kind==kind;
            // Use the game's actual sky palette, then round each exposed
            // edge and corner from the painted mask. This also works for
            // ellipses and overlapping freehand strokes, with no copied
            // background outside the bank or disconnected corner scraps.
            uint white=_masonry[(r.Bank,274)][0],black=_masonry[(r.Bank,272)][0];
            uint shadow=_masonry[(r.Bank,298)].FirstOrDefault(c=>c!=white && c!=black && c>>24==255,white);
            var art=new uint[256];
            int Scallop(int u)=>2+Math.Abs((u%8)-4)/2;
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                int dx=l?16:x,ex=e?16:15-x,dy=n?16:y,sy=s?16:15-y;
                bool outside=dx<Scallop(y) || ex<Scallop(y) || dy<Scallop(x) || sy<Scallop(x);
                bool Round(int a,int b)=>a<8 && b<8 && (8-a)*(8-a)+(8-b)*(8-b)>38;
                outside|=Round(dx,dy)||Round(ex,dy)||Round(dx,sy)||Round(ex,sy);
                // Inner corners soften where a diagonal tile has been erased.
                bool Notch(int ix,int iy,int a,int b)=>at(ix,iy).Kind!=kind && a+b<4;
                outside|=l&&n&&Notch(-1,-1,x,y) || e&&n&&Notch(1,-1,15-x,y) ||
                    l&&s&&Notch(-1,1,x,15-y) || e&&s&&Notch(1,1,15-x,15-y);
                bool shade=sy<Scallop(x)+5 || dx<Scallop(y)+2 && y>7 || ex<Scallop(y)+2 && y>7;
                art[y*16+x]=outside?black:shade?shadow:white;
            }
            return art;
        }
    }
}
