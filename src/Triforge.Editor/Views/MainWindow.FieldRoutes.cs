using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal string RouteSummary="";
        internal int OpenRegions;
        private readonly HashSet<PixelPoint> _isolated=new();
        private int _fallCount;
        private DecorBook.Mark RouteMark(PixelPoint p)=>Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
        private bool InField(PixelPoint p)=>(uint)p.X<_width && (uint)p.Y<_height;
        private static bool Wet(DecorBook.Mark m)=>m?.Terrain is "auto:lake" or "dark:pool";
        private bool InGeneration(PixelPoint p,Landscape plan)
        {
            if(!InField(p))return false;
            if(!Studio)return (_whole.IsChecked==true || _mask.Contains(p)) &&
                (Output.ContainsKey(p) || !_known.ContainsKey(p) || SpanSaved.IsChecked==true);
            if(plan.Ground.ContainsKey(p) || plan.Hills.ContainsKey(p) || plan.Crags.ContainsKey(p))return true;
            return SpanSaved.IsChecked==true && Dial("Coverage")==100 && _known.ContainsKey(p);
        }
        private bool FallAllowed(PixelPoint p,Landscape plan)=>InGeneration(p,plan) &&
            !_landings.Contains(p) && !plan.Plants.ContainsKey(p) && !plan.Stone.ContainsKey(p);

        private void FinishLandscape(Landscape plan,bool replay)
        {
            // The first pass draws the actual shore and ledge masks. A route
            // can use only the surfaces that the game will let an actor cross.
            if(Routing)
            {
                var paths=plan.Paths;
                plan.Paths=new();
                try {PaintLandscape(plan);}
                finally {plan.Paths=paths;}
            }
            else PaintLandscape(plan);
            FinishRoutes(plan,replay);
        }

        private void FinishWildRoutes()
        {
            if(_propsOnMap==null)FindProps();
            int seed=_seed;
            try
            {
                _seed=(int)(WildSeed.Value??0);
                var plan=new Landscape();
                foreach(var p in OpenCells())
                    if(InGeneration(p,plan))plan.Ground[p]=Local;
                FinishRoutes(plan,false);
            }
            finally{_seed=seed;}
        }

        private void FinishRoutes(Landscape plan,bool replay)
        {
            _fallCount=0;OpenRegions=0;_isolated.Clear();
            plan.RouteCells.Clear();
            if(Routing)
            {
                foreach(var p in plan.Paths)plan.RouteCells.Add(p);
                if(!replay)PlotRoutes(plan);
                PaintRoutes(plan);
            }
            if(Cascades && (!Studio || Dial("Coverage")>0))PlanFalls(plan);
            if(CanReuse && !replay)_landLayer=new(this);
            FinishGrowth(plan,replay);
        }

        private void FinishGrowth(Landscape plan,bool replay)
        {
            if(Studio)GrowLandscape(plan,replay);
            if(!Routing && !Cascades)return;
            int tunnels=plan.Spans.Count(s=>s.Tunnel),bridges=plan.Spans.Count-tunnels;
            RouteSummary=$"Bridges {bridges}   ·   Tunnels {tunnels}   ·   Falls {_fallCount}";
            if(Routing)
            {
                var net=new WalkMap(this);
                foreach(var span in plan.Spans)net.Connect(span);
                OpenRegions=net.Regions();
                if(OpenRegions>1)
                {
                    int primary=net.Root(net.Floor.MaxBy(net.Size));
                    if(_w._project.Start is {Room:null} start && start.Map==_w._open.Id &&
                        net.Floor.Contains(new(start.X,start.Y)))primary=net.Root(new(start.X,start.Y));
                    _isolated.UnionWith(net.Floor.Where(p=>net.Root(p)!=primary));
                }
                RouteSummary+=OpenRegions switch {0=>"\nNo open routes",1=>"\nOpen ground connected",
                    _=>$"\n{OpenRegions} separate areas · check Ledges"};
            }
        }

        private sealed record SpanPlan(PixelPoint A,PixelPoint B,bool Tunnel,bool High=false)
        {
            internal bool Vertical=>A.X==B.X;
            internal int Length=>B.X-A.X+B.Y-A.Y+1;
            internal PixelPoint Cell(int u,int v=0)=>Vertical?new(A.X+v,A.Y+u):new(A.X+u,A.Y+v);
            internal IEnumerable<PixelPoint> Strip(int pad=0)
            {
                for(int u=-pad;u<Length+pad;u++)for(int v=-1;v<=1;v++)yield return Cell(u,v);
            }
        }

        // A bridge adds an edge between its ends. It never joins the deck
        // to the valley underneath. A tunnel has the same topology reversed.
        private sealed class WalkMap
        {
            private readonly ShapeWindow _owner;
            internal readonly HashSet<PixelPoint> Floor=new();
            internal readonly Dictionary<PixelPoint,List<PixelPoint>> Links=new();
            private readonly int[] _roots;
            private readonly List<PixelPoint> _blocked=new(8);
            private readonly HashSet<PixelPoint> _rim=new(),_visited=new();
            private readonly Queue<PixelPoint> _flood=new();
            private int Index(PixelPoint p)=>p.Y*_owner._width+p.X;
            internal int Root(PixelPoint p)
            {
                int i=Index(p);
                while(_roots[i]>=0)
                {
                    if(_roots[_roots[i]]>=0)_roots[i]=_roots[_roots[i]];
                    i=_roots[i];
                }
                return i;
            }
            internal int Size(PixelPoint p)=>-_roots[Root(p)];
            private void Union(PixelPoint a,PixelPoint b)
            {
                int i=Root(a),j=Root(b);
                if(i==j)return;
                if(_roots[i]>_roots[j])(i,j)=(j,i);
                _roots[i]+=_roots[j];_roots[j]=i;
            }
            internal WalkMap(ShapeWindow w,Landscape held=null)
            {
                _owner=w;
                _roots=new int[w._width*w._height];
                Array.Fill(_roots,-1);
                var map=w.SourceMap;var top=w.SourceTop;
                for(int y=0;y<w._height;y++)for(int x=0;x<w._width;x++)
                {
                    var p=new PixelPoint(x,y);
                    // Frozen scenery is painted after roads, but its solid
                    // bases must already participate in route selection.
                    if(held!=null && (held.Plants.GetValueOrDefault(p)??held.Stone.GetValueOrDefault(p))
                        is {Solid:true} or {Plant:4 or Flint or Bramble})continue;
                    var m=w.RouteMark(p);
                    // Count full 16px footing. Narrow 8px slivers on the
                    // perimeter of a bank are deliberately not destinations.
                    if(Wet(m) || m?.Surface>0 || m?.Design!=null && m.Tile!=m.Under || m?.Terrain is "wild:tree" or "wild:plant" &&
                       (m.Tile!=m.Under || m.Plant is 4 or Flint or Bramble))continue;
                    if(m?.Terrain==null && !w.OpenSoil(m?.Tile??map[y,x]))continue;
                    int upper=w.Canopy.GetValueOrDefault(p,top[y,x]);
                    if(upper>=0 && w._w._project.UpperSolid?.Contains(upper)==true)continue;
                    Floor.Add(p);
                    if(Floor.Contains(new(x-1,y)))Union(p,new(x-1,y));
                    if(Floor.Contains(new(x,y-1)))Union(p,new(x,y-1));
                }
                foreach(var c in w._known.Values.Select(m=>m.Crossing).Where(c=>c!=null).DistinctBy(c=>(c.X,c.Y)))
                    Connect(c.Vertical?new(new(c.X+1,c.Y),new(c.X+1,c.Y+c.H-1),c.Tunnel):
                        new(new(c.X,c.Y+1),new(c.X+c.W-1,c.Y+1),c.Tunnel));
            }
            internal void Connect(SpanPlan s)
            {
                if(!Floor.Contains(s.A) || !Floor.Contains(s.B))return;
                Union(s.A,s.B);
                if(!Links.TryGetValue(s.A,out var a))Links[s.A]=a=new();
                if(!Links.TryGetValue(s.B,out var b))Links[s.B]=b=new();
                a.Add(s.B);b.Add(s.A);
            }
            internal int Regions()=>Floor.Select(Root).Distinct().Count();
            // A solid footprint is safe if all of its former neighbours can
            // still meet nearby. Keep the accepted footprint out of later tests.
            internal bool CanBlock(PixelPoint p,int width,int height)
            {
                var blocked=_blocked;blocked.Clear();
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {
                    PixelPoint n=new(p.X+x,p.Y+y);
                    if(Floor.Remove(n))blocked.Add(n);
                }
                var rim=_rim;rim.Clear();
                foreach(var n in blocked)foreach(var d in Steps)
                {
                    var q=Move(n,d);
                    if(Floor.Contains(q))rim.Add(q);
                }
                if(rim.Count<2)return true;
                var queue=_flood;queue.Clear();
                var seen=_visited;seen.Clear();
                var start=rim.First();queue.Enqueue(start);seen.Add(start);
                while(queue.TryDequeue(out var n))
                {
                    rim.Remove(n);
                    if(rim.Count==0)return true;
                    foreach(var d in Steps)
                    {
                        var q=Move(n,d);
                        // Larger village foundations need room to walk around their far edge.
                        if(Math.Abs(q.X-p.X)<=Math.Max(4,width+1) && Math.Abs(q.Y-p.Y)<=Math.Max(4,height+1) && Floor.Contains(q) && seen.Add(q))queue.Enqueue(q);
                    }
                }
                Floor.UnionWith(blocked);
                return false;
            }
            internal IEnumerable<PixelPoint> Neighbours(PixelPoint p)
            {
                foreach(var d in Steps)
                {
                    var q=Move(p,d);
                    if(Floor.Contains(q))yield return q;
                }
                if(Links.TryGetValue(p,out var links))foreach(var q in links)yield return q;
            }
        }

        private void PlotRoutes(Landscape plan)
        {
            var net=new WalkMap(this,plan);
            if(net.Floor.Count==0 || Studio && (Dial("Coverage")==0 || plan.Ground.Count==0 && SpanSaved.IsChecked!=true))return;
            var avoid=new HashSet<PixelPoint>(_landings);
            ReserveCrossings(avoid);
            avoid.UnionWith(plan.Stone.Keys);avoid.UnionWith(plan.Plants.Keys);
            var top=SourceTop;
            var candidates=new List<(SpanPlan span,int score,bool road)>();
            bool Road(PixelPoint p)=>plan.Paths.Contains(p) || RouteMark(p)?.Terrain=="auto:path";
            int Height(PixelPoint p)=>Elevation(RouteMark(p)).Level;
            bool Flat(PixelPoint p)=>net.Floor.Contains(p) && Height(p)>0 && RouteMark(p)?.Ramp!=true;
            bool Allowed(PixelPoint p)
            {
                if(!InGeneration(p,plan) || avoid.Contains(p))return false;
                var m=RouteMark(p);
                int art=Canopy.GetValueOrDefault(p,top[p.Y,p.X]);
                if(art>=0 && (m?.Detail!=art || _w._project.UpperSolid?.Contains(art)==true))return false;
                if(m==null)return net.Floor.Contains(p);
                return m.Crossing==null && m.Cascade==null && m.Stamp==null && !m.Ramp &&
                    (m.Plant==0 || Wet(m) || OnRock(m.Plant)) &&
                    (m.Terrain is "auto:path" or "wild:soil" || Wet(m) || Height(p)>0 || m.Terrain==null && net.Floor.Contains(p));
            }
            // Scan in both axes, including the complete three-cell cross
            // section at each mouth, rather than testing just the centre.
            foreach(bool vertical in new[]{false,true})
            {
                int extent=vertical?_height:_width,rows=vertical?_width:_height;
                for(int mid=1;mid<rows-1;mid++)
                {
                    PixelPoint At(int u,int v=0)=>vertical?new(mid+v,u):new(u,mid+v);
                    bool Bank(int u)=>u>0 && u<extent-1 &&
                        Enumerable.Range(-1,3).All(v=>net.Floor.Contains(At(u,v)) && Height(At(u,v))==0);
                    bool PlateauAt(int u,int level)=>u>0 && u<extent-1 &&
                        Enumerable.Range(-1,3).All(v=>Flat(At(u,v)) && Height(At(u,v))==level);
                    void Offer(int start,int end,bool tunnel,bool high)
                    {
                        if(start<1 || end>=extent-1 || end-start<4 || end-start>32)return;
                        var s=new SpanPlan(At(start),At(end),tunnel,high);
                        if(!net.Floor.Contains(At(start-1)) || !net.Floor.Contains(At(end+1)))return;
                        if(s.Strip().Any(p=>!Allowed(p)))return;
                        int hits=0;
                        for(int u=start+1;u<end;u++)
                        {
                            var q=At(u);
                            if(tunnel)
                            {
                                if(Height(q)>0)hits++;
                                if(Wet(RouteMark(q)) || Enumerable.Range(-1,3).Any(v=>Wet(RouteMark(At(u,v)))))return;
                            }
                            else if(high)
                            {
                                if(Height(q)==0)hits++;
                                if(Height(q)>Height(s.A) || Flat(q))return;
                            }
                            else
                            {
                                if(Enumerable.Range(-1,3).Any(v=>Height(At(u,v))>0))return;
                                if(Wet(RouteMark(q)))hits++;
                            }
                        }
                        if(hits<(tunnel?3:1))return;
                        int roads=0;
                        foreach(int u in new[]{start-1,start,end,end+1})
                        {
                            if(!Road(At(u)))continue;
                            // A three-wide road should meet the middle of the
                            // lane at both ends, even across successive spans.
                            roads+=3;
                            for(int k=1;k<=3;k++)
                            {
                                if(!Road(At(u,-k)) || !Road(At(u,k)))break;
                                roads+=2;
                            }
                        }
                        int edge=Math.Min(Math.Min(start,extent-1-end),Math.Min(mid,rows-1-mid));
                        int score=s.Length*20+Math.Abs(mid-rows/2)*3+Noise(s.A.X,s.A.Y,742)%13-roads*90+
                            Math.Max(0,4-edge)*35;
                        candidates.Add((s,score,roads>0));
                    }
                    for(int i=1;i<extent-2;i++)
                    {
                        var p=At(i);
                        bool wet=Wet(RouteMark(p)),high=Height(p)>0;
                        if(!wet && !high)continue;
                        if(high && Flat(p) && !Flat(At(i+1)) && PlateauAt(i,Height(p)))
                        {
                            int e=i+1;
                            while(e<extent-1 && e-i<=32 && !Flat(At(e)))e++;
                            if(PlateauAt(e,Height(p)))Offer(i,e,false,true);
                        }
                        if(wet?Wet(RouteMark(At(i-1))):Height(At(i-1))>0)continue;
                        int right=i;
                        while(right<extent && right-i<=31 && (wet?Wet(RouteMark(At(right))):Height(At(right))>0))right++;
                        int left=i-1;
                        while(left>=1 && i-left<=4 && !Bank(left))left--;
                        while(right<extent-1 && right-i<=32 && !Bank(right))right++;
                        if(wet && right-left<4)
                        {
                            if(Bank(left-1))left--;
                            if(right-left<4 && Bank(right+1))right++;
                        }
                        if(Bank(left) && Bank(right))Offer(left,right,high,false);
                    }
                }
            }

            var ordered=candidates.OrderBy(c=>c.score).ToList();
            bool Fits(SpanPlan s)=>!s.Strip().Any(avoid.Contains);
            void Pick(SpanPlan s)
            {
                plan.Spans.Add(s);net.Connect(s);
                foreach(var p in s.Strip(1))avoid.UnionWith(Around(p,1));
            }
            // First pay for passages that actually join disconnected land.
            // Then consider a short cut only when walking around costs more.
            foreach(var (s,_,_) in ordered)
                if(net.Root(s.A)!=net.Root(s.B) && Fits(s))Pick(s);
            int branches=Studio?Dial("Connections"):2;
            foreach(bool tunnel in new[]{true,false})
            {
                if(plan.Spans.Any(s=>s.Tunnel==tunnel))continue;
                foreach(var (s,_,road) in ordered)
                {
                    if(s.Tunnel!=tunnel || !Fits(s))continue;
                    if(!road && Nearby(s,net,s.Length+(tunnel?5:8)))continue;
                    Pick(s);break;
                }
            }
            if(Studio && net.Regions()>1 && RepairConnections(plan,net))
            {
                net=new WalkMap(this,plan);
                foreach(var span in plan.Spans)net.Connect(span);
            }
            if(!Studio || !Frozen("Paths"))LinkTrails(plan,net,branches);
        }

        // Search from the main landmass. Prefer existing ramps, then add the
        // fewest missing ramp cells. A bank can narrow only where no complete
        // span fits. Never carve saved art, a locked layer or a crossing.
        private bool RepairConnections(Landscape plan,WalkMap net)
        {
            bool grade=!Frozen("Elevation") && Dial("Ramps")>0;
            bool rock=grade && !Frozen("Geology");
            bool banks=!Frozen("Water");
            if(!grade && !banks)return false;
            var reserved=plan.Spans.SelectMany(s=>s.Strip()).ToHashSet();
            int Cost(PixelPoint p)
            {
                if(net.Floor.Contains(p))return 1;
                if(reserved.Contains(p))return 0;
                if(grade && plan.Hills.ContainsKey(p) || rock && plan.Crags.ContainsKey(p))return 17;
                if(banks && plan.Water.Contains(p))return 115;
                return 0;
            }
            var parts=net.Floor.GroupBy(net.Root).OrderByDescending(g=>g.Count()).ToArray();
            var queue=new PriorityQueue<PixelPoint,int>();
            var prev=new Dictionary<PixelPoint,PixelPoint>();
            var dist=new Dictionary<PixelPoint,int>();
            foreach(var p in parts[0]){queue.Enqueue(p,0);dist[p]=0;prev[p]=p;}
            while(queue.TryDequeue(out var p,out int cost))
            {
                if(cost!=dist[p])continue;
                void Visit(PixelPoint q)
                {
                    int step=Cost(q);
                    if(step==0 || cost+step>=dist.GetValueOrDefault(q,int.MaxValue))return;
                    prev[q]=p;dist[q]=cost+step;
                    queue.Enqueue(q,cost+step);
                }
                foreach(var d in Steps)Visit(Move(p,d));
                if(net.Links.TryGetValue(p,out var links))foreach(var n in links)Visit(n);
            }
            var gates=new HashSet<PixelPoint>();
            var shallows=new HashSet<PixelPoint>();
            foreach(var part in parts.Skip(1))
            {
                var end=part.MinBy(p=>dist.GetValueOrDefault(p,int.MaxValue));
                if(!prev.ContainsKey(end))continue;
                for(var q=end;prev[q]!=q;q=prev[q])
                {
                    if(net.Floor.Contains(q))continue;
                    if(plan.Water.Contains(q))shallows.Add(q);else gates.Add(q);
                }
            }
            if(gates.Count+shallows.Count==0)return false;
            foreach(var p in gates)
            {
                var group=plan.Hills.ContainsKey(p)?plan.Hills:plan.Crags;
                group[p]=group[p] with {Ramp=true,Ivy=-1};
                var mate=Steps.Select(d=>Move(p,d)).FirstOrDefault(q=>group.ContainsKey(q) &&
                    !reserved.Contains(q) && !group[q].Ramp && !net.Floor.Contains(q),new PixelPoint(-1,-1));
                if(mate.X>=0)group[mate]=group[mate] with {Ramp=true,Ivy=-1};
            }
            plan.Water.ExceptWith(shallows);
            Output.Clear();Canopy.Clear();
            var paths=plan.Paths;plan.Paths=new();
            try {PaintLandscape(plan);}
            finally {plan.Paths=paths;}
            return true;
        }

        private static bool Nearby(SpanPlan s,WalkMap net,int limit)
        {
            var queue=new Queue<(PixelPoint p,int d)>();
            var seen=new HashSet<PixelPoint>{s.A};
            queue.Enqueue((s.A,0));
            while(queue.TryDequeue(out var t))
            {
                if(t.p==s.B)return true;
                if(t.d>=limit)continue;
                foreach(var q in net.Neighbours(t.p))if(seen.Add(q))queue.Enqueue((q,t.d+1));
            }
            return false;
        }

        private void LinkTrails(Landscape plan,WalkMap net,int branches)
        {
            int width=Studio?Dial("Width"):2;
            double bend=Studio?Dial("Winding")*.01:.35;
            int Distance(PixelPoint a,PixelPoint b)=>Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
            var home=_w._project.Start;
            var origin=home is {Room:null} && home.Map==_w._open.Id?new PixelPoint(home.X,home.Y):new(_width/2,_height/2);
            var endpoints=plan.Spans.SelectMany(s=>new[]{s.Cell(-1),s.Cell(s.Length)}).ToHashSet();
            foreach(var (p,m) in _known)
                if(m.Design!=null && m.Foot==p.Y)endpoints.Add(new(p.X,p.Y+2));
            foreach(var e in _w._events)endpoints.Add(new(e.X,e.Y));
            var saved=_known.Where(k=>k.Value.Terrain=="auto:path").Select(k=>k.Key).ToHashSet();
            foreach(var p in saved)
                if(Steps.Count(d=>saved.Contains(Move(p,d)))<=1)endpoints.Add(p);
            var regions=net.Floor.GroupBy(net.Root).OrderByDescending(g=>g.Count()).ToArray();
            foreach(var area in regions)
            {
                var targets=endpoints.Where(p=>net.Floor.Contains(p) && net.Root(p)==area.Key).ToHashSet();
                if(area!=regions[0] && targets.Count==0)continue;
                // Start the trail beside the spawn clearing. Fanning every
                // branch out of its protected centre leaves a square hole.
                var hub=area.MinBy(p=>Distance(p,origin)+(_landings.Contains(p)?width+3:0));
                if(area==regions[0])
                {
                    int start=Noise(81,6,810)%4;
                    for(int k=0;k<=branches;k++)
                    {
                        int side=(start+(k==1?2:k==2?1:k))%4;
                        int x=side==1?_width-1:side==3?0:_width*(22+Noise(k,0,312)%57)/100;
                        int y=side==0?_height-1:side==2?0:_height*(22+Noise(k,1,312)%57)/100;
                        targets.Add(area.MinBy(p=>Distance(p,new(x,y))));
                    }
                }
                var q=new PriorityQueue<PixelPoint,double>();
                var remaining=new HashSet<PixelPoint>(targets);
                // A cell can be approached from four sides. Evaluate its
                // terrain cost once, and stop once every target is settled.
                var weights=new Dictionary<PixelPoint,double>();
                double WeightAt(PixelPoint n)
                {
                    if(weights.TryGetValue(n,out double known))return known;
                    if(_landings.Contains(n))return 12;
                    if(saved.Contains(n))return .3;
                    if(RouteMark(n)?.Ramp==true)return .7;
                    double noise=PatchNoise(n,464,4.8);
                    int blocked=0;
                    if(width>1)foreach(var dir in Steps)if(!net.Floor.Contains(Move(n,dir)))blocked++;
                    return weights[n]=1+bend*11*noise*noise+blocked*.85;
                }
                var costs=new Dictionary<PixelPoint,double>{{hub,0}};
                var prev=new Dictionary<PixelPoint,PixelPoint>{{hub,hub}};
                q.Enqueue(hub,0);
                while(q.TryDequeue(out var p,out var cost))
                {
                    if(cost>costs[p])continue;
                    if(remaining.Remove(p) && remaining.Count==0)break;
                    foreach(var n in net.Neighbours(p))
                    {
                        int distance=Distance(n,p);
                        double weight=distance>1?distance*.72:WeightAt(n);
                        double next=cost+weight;
                        if(next>=costs.GetValueOrDefault(n,double.MaxValue))continue;
                        costs[n]=next;prev[n]=p;q.Enqueue(n,next);
                    }
                }
                // A common approach to every destination is a dead-end spur
                // at the arbitrary search origin. Keep the walking clearance
                // there, but only lay dirt between actual destinations.
                var trunk=new HashSet<PixelPoint>();
                if(targets.Count>1 && !targets.Contains(hub))
                {
                    var counts=new Dictionary<PixelPoint,int>();
                    foreach(var t in targets)
                        for(var p=t;p!=hub;p=prev[p])counts[p]=counts.GetValueOrDefault(p)+1;
                    foreach(var (p,hits) in counts)
                        if(hits==targets.Count && Distance(p,hub)<=3)trunk.Add(prev[p]);
                }
                foreach(var dest in targets)
                {
                    for(var p=dest;;p=prev[p])
                    {
                        plan.RouteCells.Add(p);
                        if(!trunk.Contains(p))for(int j=0;j<width;j++)for(int i=0;i<width;i++)
                        {
                            var n=new PixelPoint(p.X+i-width/2,p.Y+j-width/2);
                            if(!net.Floor.Contains(n) || !plan.Ground.ContainsKey(n) ||
                                _landings.Contains(n) && (n==origin || _w._events.Any(e=>e.X==n.X && e.Y==n.Y)) ||
                                plan.Plants.ContainsKey(n) || plan.Stone.ContainsKey(n))continue;
                            var m=RouteMark(n);
                            if(m?.Terrain is not (null or "wild:soil") &&
                                !(m.Terrain=="auto:hill" && Plateau(m) && (plan.Hills.ContainsKey(n) || plan.Crags.ContainsKey(n))))continue;
                            // The spacing buffer is for solid props and other
                            // spans. Dirt should run right up to the threshold.
                            plan.Paths.Add(n);
                        }
                        if(p==hub)break;
                    }
                }
            }
        }

        private void PaintRoutes(Landscape plan)
        {
            var map=SourceMap;var top=SourceTop;
            var net=new HashSet<PixelPoint>(plan.Paths);
            foreach(var (p,m) in _known.Concat(Output))
                if(m.Terrain=="auto:path" || m.Ramp)net.Add(p);
            foreach(var s in plan.Spans)
                for(int u=0;u<s.Length;u++)net.Add(s.Cell(u));
            var contour=new Contour((x,y)=>net.Contains(new(x,y)),!Studio || Dial("Width")==1);
            int palette=Studio?plan.PathClimate:-1;
            foreach(var p in plan.Paths)
            {
                var m=RouteMark(p)??new(map[p.Y,p.X],0);
                if(m.Terrain=="auto:hill" && Plateau(m) && (plan.Hills.ContainsKey(p) || plan.Crags.ContainsKey(p)))
                {
                    Output[p]=m with {Tile=PathBlend(p,net,m.Tile,contour,palette),Trail=true};
                    continue;
                }
                if(m.Terrain is not (null or "wild:soil") || m.Stamp!=null || m.Crossing!=null)continue;
                Output[p]=m with{Tile=PathBlend(p,net,m.Tile,contour,palette),Under=m.Tile,Terrain="auto:path",Foot=-1};
            }
            FinishRoadEdges(plan.Paths,net,contour,p=>plan.Ground.ContainsKey(p) && !_landings.Contains(p),_=>palette);
            foreach(var s in plan.Spans)
            {
                var origin=s.Cell(0,-1);
                var span=new DecorBook.Passage(origin.X,origin.Y,s.Vertical?3:s.Length,s.Vertical?s.Length:3,s.Vertical,s.Tunnel,-1,-1);
                foreach(var p in s.Strip(1))plan.RouteCells.Add(p);
                for(int u=0;u<s.Length;u++)for(int v=-1;v<=1;v++)
                {
                    var p=s.Cell(u,v);
                    var m=RouteMark(p)??new(map[p.Y,p.X],0);
                    int before=Canopy.GetValueOrDefault(p,top[p.Y,p.X]);
                    var art=s.Tunnel?TunnelMouth(p,m,span,before):BridgeArt(u,v+1,s.Length,s.Vertical);
                    int id=art.Any(c=>c!=0)?Variant(art):-1;
                    Output[p]=m with {Crossing=span with {Art=id,Previous=before}};
                    Canopy[p]=id;
                }
            }
        }
    }
}
