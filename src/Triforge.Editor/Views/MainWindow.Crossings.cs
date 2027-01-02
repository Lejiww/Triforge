using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Direct pencil, stamp, fill and eraser edits must not strand half a
    // crossing on either layer. Remove crossing is a separate journal action.
    private void GuardPassages()
    {
        if(_open?.Kind!=MapKind.Field || _marksBefore==null)return;
        var current=Painted;
        var saved=UpperPainting?_decor.Depth.GetValueOrDefault($"{OpenKey}/0/{current.GetLength(1)}/{current.GetLength(0)}"):_marksBefore;
        if(saved==null)return;
        var back=new List<(int,int,int)>();
        foreach(var (key,m) in saved)
        {
            if(m.Crossing==null && m.Cascade==null && m.Design==null)continue;
            int x=key&65535,y=key>>16;
            if((uint)x>=current.GetLength(1) || (uint)y>=current.GetLength(0) ||
                _strokeBefore[y,x]!=(UpperPainting?m.Crossing?.Art??m.Cascade?.Art??m.Crown:m.Tile))continue;
            if(_marksBefore.TryGetValue(key,out var old))_marksNow[key]=old;
            else _marksNow.Remove(key);
            if(current[y,x]!=_strokeBefore[y,x])back.Add((x,y,_strokeBefore[y,x]));
        }
        if(back.Count==0)return;
        Apply(back);
        _state.Text="Remove the structure, crossing or waterfall with Terrain before you change this place.";
    }

    internal sealed partial class ShapeWindow
    {
        internal readonly ComboBox CrossTool=Options("Timber bridge","Tunnel through hill","Remove crossing","Reblend tunnel");
        internal readonly CheckBox AutoBridge=new(){Content="Bridge gaps between hills",IsChecked=true};
        private bool Crossings=>Style=="Bridges & tunnels";
        internal string _crossStatus;

        private void CrossingSettings()
        {
            CrossTool.IsVisible=Crossings;
            AutoBridge.IsVisible=Style=="Dirt path" && CustomField;
            if(AutoBridge.IsVisible)_note.Text="Cross one ledge for a ramp. Drag straight between two level hilltops for a bridge.";
            if(!Crossings)return;
            _amount.IsVisible=_density.IsVisible=_shuffle.IsVisible=_protect.IsVisible=false;
            _note.Text=CrossTool.SelectedIndex switch {
                1=>"Drag across a hill from low ground to low ground. The hilltop stays walkable.",
                2=>"Touch a bridge or tunnel to lift it and restore the land beneath it.",
                3=>"Touch a saved tunnel to blend both entrances into the hill. The route stays in place.",
                _=>"Drag from one flat hilltop to another at the same height. Leave room beneath for a trail or river."};
            _help.Text="Draw one straight crossing at a time, across or down. It snaps to three tiles wide. Clear to redraw.";
        }

        private void ReserveCrossings(HashSet<PixelPoint> reserved)
        {
            if(_w._open?.Kind==MapKind.Field)_w.ReservePortalAccess(_w._open.Id,reserved);
            foreach(var (p,m) in _known)
            {
                if(m.Cascade!=null)reserved.Add(p);
                if(!Building && m.Design!=null)
                {
                    reserved.Add(p);
                    if(p.Y==m.Foot)reserved.Add(new(p.X,p.Y+1));
                }
                if(m.Crossing is not {} c)continue;
                reserved.Add(p);
                // Space at either landing and along the perpendicular route.
                if(p.X==c.X || p.X==c.X+c.W-1)
                {
                    int dx=p.X==c.X?-1:1;
                    for(int n=1;n<=2;n++)reserved.Add(new(p.X+n*dx,p.Y));
                }
                if(p.Y==c.Y || p.Y==c.Y+c.H-1)
                {
                    int dy=p.Y==c.Y?-1:1;
                    for(int n=1;n<=2;n++)reserved.Add(new(p.X,p.Y+n*dy));
                }
            }
        }

        // Keep an entire span together through terrain refinement, scatter and reflow.
        private void KeepCrossings()
        {
            if(Output.Count==0 && Canopy.Count==0)return;
            if(_known==null)FindProps();
            var roofs=BlendingRegions?BlendTunnelRoofs():null;
            foreach(var (p,m) in _known)
            {
                if(roofs?.Contains(p)==true)continue;
                if(m.Crossing!=null || !Waterfalls && m.Cascade!=null || !Building && m.Design!=null){ Output.Remove(p);Canopy.Remove(p); }
            }
        }

        private bool PlanCrossing()
        {
            bool auto=Style=="Dirt path" && CustomField && AutoBridge.IsChecked==true && !Refining;
            if(!CustomField || !(auto || Crossings) || _mask.Count==0)return false;
            if(_propsOnMap==null)FindProps();
            var map=_w.Painted;
            var top=_w.UpperOf(_w.OpenKey);
            bool Stop(string reason){_crossStatus=reason;return true;}
            if(!auto && CrossTool.SelectedIndex==3)return Stop(ReblendTunnels());
            if(!auto && CrossTool.SelectedIndex==2)
            {
                var remove=_mask.Select(p=>_known.GetValueOrDefault(p)?.Crossing)
                    .Where(c=>c!=null).Select(c=>(c.X,c.Y)).ToHashSet();
                foreach(var (p,m) in _known)
                    if(m.Crossing is {} c && remove.Contains((c.X,c.Y)))
                    {
                        Output[p]=m with {Crossing=null};
                        if(top[p.Y,p.X]==c.Art)Canopy[p]=c.Previous;
                    }
                return Stop(Output.Count==0?"Touch a saved crossing.":"Restore ground  ·  one undo step");
            }
            int x0=_mask.Min(p=>p.X),x1=_mask.Max(p=>p.X),y0=_mask.Min(p=>p.Y),y1=_mask.Max(p=>p.Y);
            bool vertical=y1-y0>x1-x0,tunnel=!auto && CrossTool.SelectedIndex==1;
            int a=vertical?y0:x0,b=vertical?y1:x1,mid=vertical?(x0+x1+1)/2:(y0+y1+1)/2;
            PixelPoint At(int u,int v=0)=>vertical?new(mid+v,u):new(u,mid+v);
            DecorBook.Mark Mark(int u,int v=0)=>_known.GetValueOrDefault(At(u,v));
            int Rise(int u)=>Mark(u)?.Rise??0;
            bool Flat(int u)=>Mark(u) is {Rise:>0,Surface:0,Ramp:false};
            if(b-a<4 || (vertical?x1-x0:y1-y0)>Math.Max(5,(b-a)/2) ||
                Enumerable.Range(a+1,b-a-1).Any(i=>!_mask.Contains(At(i))))
                return !auto && Stop("Draw a longer, straight stroke across or down.");
            if(mid<=0 || mid+1>=(vertical?_width:_height))return !auto && Stop("Leave space for both edges.");
            int start,end;
            if(tunnel)
            {
                int left=a,right=b;
                while(left<=b && Rise(left)==0)left++;
                while(right>=a && Rise(right)==0)right--;
                if(left<=a || right>=b || right-left<2 || Enumerable.Range(left,right-left+1).Any(i=>Rise(i)==0))
                    return Stop("Cross one continuous hill. Start and finish on low ground.");
                start=left-1;end=right+1;
            }
            else
            {
                int left=a,right=b;
                while(left<=b && !Flat(left))left++;
                while(right>=a && !Flat(right))right--;
                if(right-left<4 || !Enumerable.Range(left+1,right-left-1).Any(i=>Rise(i)==0))
                    return !auto && Stop("Connect two flat hilltops across a low gap.");
                int height=Rise(left);
                if(height!=Rise(right))return Stop("Choose two hilltops at the same height.");
                // Snap both landings to the last row of turf before the drop.
                bool Landing(int u)=>Enumerable.Range(-1,3).All(v=>Mark(u,v) is {Surface:0,Ramp:false} m && m.Rise==height);
                while(left<right && !Landing(left))left++;
                while(right>left && !Landing(right))right--;
                while(left<right && Landing(left+1))left++;
                while(right>left && Landing(right-1))right--;
                if(right-left<4 || !Enumerable.Range(left+1,right-left-1).Any(i=>Rise(i)==0))
                    return Stop("Each landing needs three clear tiles across.");
                start=left;end=right;
            }
            int length=end-start+1;
            var origin=At(start,-1);
            var span=new DecorBook.Passage(origin.X,origin.Y,vertical?3:length,vertical?length:3,vertical,tunnel,-1,-1);
            bool valley=false;
            for(int u=start;u<=end;u++)
            {
                bool low=true;
                for(int v=-1;v<=1;v++)
                {
                    var p=At(u,v);
                    var m=Mark(u,v);
                    int upper=top[p.Y,p.X],tile=map[p.Y,p.X];
                    if(m?.Design!=null)return Stop("Remove the building here first.");
                    if(m?.Cascade!=null)return Stop("Remove the waterfall here first.");
                    if(m?.Crossing!=null)return Stop("Remove the existing crossing here first.");
                    if(m?.Stamp!=null || m?.Plant>0 && !Wet(m) || m?.Ramp==true || m?.Terrain is "wild:tree" or "wild:plant" ||
                        upper>=0 && upper!=m?.Detail || _w._project.UpperSolid?.Contains(upper)==true ||
                        m?.Rise is not >0 && m?.Terrain is not ("auto:lake" or "dark:pool" or "auto:path" or "wild:soil") && !RegionalGround(tile))
                        return Stop("Clear the route of scenery, ramps and upper artwork first.");
                    if(m?.Rise>0)low=false;
                    if(tunnel)
                    {
                        if((u==start || u==end) ? m?.Rise>0 || Wet(m) : m?.Rise is not >0)
                            return Stop("Choose a straight section with three dry tiles across both mouths.");
                    }
                    else if(m?.Rise>Rise(start) || Flat(u) && u>start+1 && u<end-1)
                        return Stop("Choose a clear gap between neighboring hills.");
                }
                valley|=low;
            }
            if(!tunnel && !valley)return Stop("Leave a clear valley between the hills.");
            for(int u=start;u<=end;u++)for(int v=-1;v<=1;v++)
            {
                var p=At(u,v);
                var m=Mark(u,v)??new DecorBook.Mark(map[p.Y,p.X],0);
                var art=tunnel?TunnelMouth(p,m,span,top[p.Y,p.X]):BridgeArt(u-start,v+1,length,vertical);
                int picture=art.Any(c=>c!=0)?Variant(art):-1;
                Output[p]=m with {Crossing=span with {Art=picture,Previous=top[p.Y,p.X]}};
                Canopy[p]=picture;
            }
            return Stop($"{(tunnel?"Tunnel":"Timber bridge")}  ·  {length} × 3 tiles\nTwo routes  ·  one undo step");
        }

        private uint[] BridgeArt(int along,int across,int length,bool vertical)
        {
            uint[] px=new uint[256];
            uint soil=_atlas.Colors[2][7],wood=Tint(soil,0xff559ad3,55);
            uint ink=Shade(wood,32),dark=Shade(wood,52),beam=Shade(wood,74),edge=Shade(wood,134);
            uint stone=Tint(soil,0xffa2a9aa,65),rim=Shade(stone,125);
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                int u=along*16+(vertical?y:x),v=across*16+(vertical?x:y);
                int end=Math.Min(u,length*16-1-u),side=Math.Min(v,47-v);
                int i=y*16+x;
                int plank=u%8;
                int grain=(u*7+v/4+u/8*3)%11;
                uint c=plank==0?dark:plank==1?edge:plank==7?beam:
                    Shade(wood,94+(u/8*7%4)*4+(grain==1?-11:grain==5?9:0));
                if(side<8)c=Shade(c,78);
                if(side==8 && plank==4)c=dark;
                if(side==9 && plank==4)c=edge;
                if(side>10 && ((u/8*13+19)%26-v) is 0 or 1 && plank is 3 or 4)c=Shade(wood,81);
                if(end<5)c=end==0?ink:end==1?edge:end==4?dark:beam;
                if(side<6)
                {
                    c=side switch {0 or 5=>ink,1=>edge,2 or 3=>wood,_=>dark};
                    if(u%32 is 12 or 13)c=side==1?rim:Shade(stone,75);
                }
                int intervals=Math.Max(1,(length*16-11+16)/32);
                int post=Math.Abs(u-5-(int)Math.Round(Math.Round((u-5.0)*intervals/(length*16-11))*(length*16-11)/intervals));
                if(post<=4 && side<=8)
                {
                    if((post==4 && side is 0 or 8))continue;
                    c=post==4 || side is 0 or 8?ink:side==1 || post==3?edge:
                        side>=6?dark:side is 3 or 4 && post<=1?beam:wood;
                }
                if(!vertical && v>=42 && post>4)c=v switch {42=>edge,43=>beam,44=>dark,45=>beam,_=>ink};
                if(vertical && v>=44 && post>4)c=v==44?beam:v==45?dark:ink;
                px[i]=c;
            }
            return px;
        }
    }
}
