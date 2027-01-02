using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using Native=Triforge.ZeldaGame.Sprite;

namespace Triforge.Modding;

internal sealed partial class FieldTerrain
{
    internal sealed record Passage(int X,int Y,int W,int H,bool Vertical,bool Tunnel,int Art,int Previous);
    internal sealed class SpanRoute
    {
        private readonly int _x,_y,_length;
        private readonly bool _vertical,_tunnel;
        private readonly record struct Walker(int U,int V,bool Along);
        private readonly Dictionary<int,Walker> _walkers=new();
        internal SpanRoute(Passage p)
        {
            _x=p.X*16;_y=p.Y*16;_vertical=p.Vertical;_tunnel=p.Tunnel;
            _length=16*(_vertical?p.H:p.W);
        }
        private (int u,int v) Local(int x,int y)=>_vertical?(y-_y,x-_x):(x-_x,y-_y);
        internal void Clear()=>_walkers.Clear();
        internal void Leave(int slot)=>_walkers.Remove(slot);

        // Determine the route from the feet at entry. Never infer it again
        // from an actor's facing or a collision probe halfway across.
        internal void Track(int slot,int x,int y)
        {
            var (u,v)=Local(x,y);
            if(u< -32 || u>=_length+32 || v< -32 || v>=80){Leave(slot);return;}
            bool was=_walkers.TryGetValue(slot,out var prev) && Math.Abs(u-prev.U)<=24 && Math.Abs(v-prev.V)<=24;
            bool along;
            if(u<12 || u>=_length-12)along=true;
            else if(v<0 || v>=48)along=false;
            else if(was)along=prev.Along;
            else along=!_tunnel; // A new spawn on the crossing stands on its visible surface.
            _walkers[slot]=new(u,v,along);
        }
        internal bool Below(int slot)=>_walkers.TryGetValue(slot,out var a) && a.Along==_tunnel;
        internal bool Separated(int a,int b)=>_walkers.TryGetValue(a,out var first) &&
            _walkers.TryGetValue(b,out var second) && first.Along!=second.Along &&
            InSpan(first) && InSpan(second);
        private bool InSpan(Walker w)=>w.U>=0 && w.U<_length && w.V>=-12 && w.V<60;
        internal byte Surface(int slot,int x,int y,byte original)
        {
            var (u,v)=Local(x,y);
            if((uint)u>=_length || (uint)v>=48 || !_walkers.TryGetValue(slot,out var w) || !w.Along)
                return original;
            // Two 8px guard strips flank a 32px lane. A perpendicular
            // traveller still sees the real hillside, trail or river.
            return (byte)(v<8 || v>=40?1:0);
        }
        internal bool Covered(int slot,int x,int y)
        {
            var (u,v)=Local(x,y);
            if((uint)u>=_length || (uint)v>=48 || !Below(slot))return false;
            if(!_tunnel)return true;
            int side=Math.Min(v,47-v),curve=Math.Max(0,17-side);
            return Math.Min(u,_length-1-u)>=32-(curve*curve+9)/19-6;
        }
    }

    private readonly List<SpanRoute> _routes=new();
    private static FieldTerrain _here;
    private static int _scrollX,_scrollY;
    private static readonly Func<int,int,int,bool> Occlude=Covered;
    private static readonly Func<int,bool> Different=k=>!SameRoute(-1,k);
    private static bool Covered(int slot,int sx,int sy)
    {
        if(_here!=null)foreach(var r in _here._routes)
            if(r.Covered(slot,sx+_scrollX,sy+_scrollY))return true;
        return false;
    }
    internal static bool SameRoute(int a,int b)
    {
        if(_here!=null)foreach(var r in _here._routes)if(r.Separated(a,b))return false;
        return true;
    }
    internal static byte CrossingAttr(int x,int y,byte attr)
    {
        if(_here!=null)foreach(var r in _here._routes)
            attr=r.Surface(ItemOrigin.RunningSprite,(x&~7)+4,(y&~7)+4,attr);
        return attr;
    }

    internal static void TrackRoutes()
    {
        FieldTerrain field=null;
        if(Fields.Count>0 && !Game.World.IsIndoors && ModWorldRegistry.Instance.Current is {} world)
            Fields.TryGetValue(world,out field);
        if(field?._routes.Count==0)field=null;
        if(_here!=field)
        {
            if(_here!=null)foreach(var r in _here._routes)r.Clear();
            _here=field;
            Ppu.PassageCover=field==null?null:Occlude;
            Native.DifferentRoute=field==null?null:Different;
            if(field!=null)OamOwners.ModsTrack=true;
        }
        if(field==null)return;
        _scrollX=BG2HOFS_copy2;_scrollY=BG2VOFS_copy2;
        foreach(var r in field._routes)
        {
            r.Track(-1,link_x_coord+8,link_y_coord+16);
            for(int k=0;k<=ExtSpriteSlots.Last;k++)
                if(sprite_state[k]!=0)r.Track(k,Native.Sprite_GetX(k)+8,Native.Sprite_GetY(k)+12);
                else r.Leave(k);
        }
    }

    // Reject stale or partially overwritten groups as a unit. Only an
    // intact span may change the movement rules of its map.
    private HashSet<int> AttachCrossings(Dictionary<int,Mark> marks,BookMap map,int[] lower,int[] upper,
        ModWorld world,OwnTiles own,List<int> solid)
    {
        var owned=new HashSet<int>();
        foreach(var group in marks.Where(k=>k.Value?.Crossing!=null)
            .GroupBy(k=>(k.Value.Crossing.X,k.Value.Crossing.Y)))
        {
            var c=group.First().Value.Crossing;
            if(c.X<0 || c.Y<0 || c.W<3 || c.H<3 || c.X>map.Width-c.W || c.Y>map.Height-c.H ||
                (c.Vertical?c.W:c.H)!=3 || (c.Vertical?c.H:c.W)<5 || group.Count()!=c.W*c.H)continue;
            bool Valid(KeyValuePair<int,Mark> k)
            {
                var p=k.Value.Crossing;
                int x=k.Key&65535,y=k.Key>>16,i=y*map.Width+x;
                return x>=c.X && x<c.X+c.W && y>=c.Y && y<c.Y+c.H && p.W==c.W && p.H==c.H &&
                    p.Vertical==c.Vertical && p.Tunnel==c.Tunnel && lower[i]==k.Value.Tile && upper[i]==p.Art &&
                    (p.Art==-1 && c.Tunnel || p.Art>=BookMap.OwnBase && own.Has(p.Art) &&
                        solid?.Contains(p.Art)!=true);
            }
            if(!group.All(Valid))continue;
            _routes.Add(new(c));
            foreach(var (key,mark) in group)
            {
                int x=key&65535,y=key>>16;
                var p=mark.Crossing;
                owned.Add(key);
                upper[y*map.Width+x]=p.Previous;
                if(p.Art>=0 && own.Find(p.Art,out var sheet,out int frame,out _))Game.World.Tiles.SetPicture(world,x*16,y*16,sheet,frame,TileLayer.Upper);
            }
        }
        if(_routes.Count!=0)Game.Log.Write("Terrain",$"Field {map.Id}, {_routes.Count} two-level crossings");
        return owned;
    }
}
