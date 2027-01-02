using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed record DungeonSite(MapNode Map,int Key,string Script,bool Arch,HashSet<PixelPoint> Spots,PixelPoint? Suggested)
    {
        internal bool[,] Walk {get;init;}
        internal bool[,] Clear {get;init;}
        internal int[,] Rock {get;init;}
        internal int[,] Obstructions {get;init;}
        internal int[,] Obstacles {get;init;}
        internal bool Field=>Map.Kind==MapKind.Field;
        // A visible portal senses proximity, whereas stone stairs trigger on one tile.
        internal int ReturnGap=>Arch?2:3;
    }
    private List<MapNode> GateMaps()=>Maps.SelectMany(All)
        .Where(n=>n.Kind==MapKind.Field || n.Kind==MapKind.Area && n.Id is >=0 and <0x80)
        .DistinctBy(n=>(n.Kind,n.Id))
        .OrderByDescending(n=>n.Kind==_open?.Kind && n.Id==_open.Id).ThenByDescending(n=>n.Kind==MapKind.Field).ToList();

    // Flood only terrain walkable on foot. A gate needs a clear apron and
    // room to return outside its own touch cells. Never clear a stamp to fit.
    internal DungeonSite GateSite(MapNode map,bool arch,PixelPoint? route=null,HashSet<int> existingDoors=null,int[,] underlay=null,bool cave=false)
    {
        bool field=map.Kind==MapKind.Field;
        arch&=field;
        int id=map.Id,key=field?FieldKey(id):id;
        string script=field?EventBook.FieldKey(id):EventBook.MapKey(false,id);
        var ground=underlay??_work.GetValueOrDefault(key)??LoadTiles(key);
        int h=ground.GetLength(0),w=ground.GetLength(1);
        var upper=UpperOf(key);
        var marks=_decor.Depth.GetValueOrDefault($"{key}/0/{w}/{h}");
        var types=field?_project.TypesOf(_project.Map(id)):null;
        var local=_book.Events.Where(e=>e.Map==script && existingDoors?.Contains(e.Id)!=true).ToArray();
        var blocked=local.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
        if(field)ReservePortalAccess(id,blocked);
        foreach(var e in _book.Events)
        foreach(var cmd in e.Pages.SelectMany(p=>p.Commands))
            if(cmd.Op=="transfer" && cmd.Arg(0)==(field?3:0) && cmd.Arg(1)==id)
                blocked.Add(new(cmd.Arg(2),cmd.Arg(3)));
        void Reserve(int x,int y,int margin)
        {
            for(int j=y-margin;j<=y+margin;j++)for(int i=x-margin;i<=x+margin;i++)blocked.Add(new(i,j));
        }
        foreach(var e in local.Where(e=>e.Pages.Any(p=>p.Sprite>=0)))
            Reserve(e.X,e.Y,e.Pages.Any(p=>p.GameBehavior)?4:1);
        if(!field)
            for(int stage=0;stage<3;stage++)
            foreach(var e in Engine.Events.OfArea(id,MapCatalog.Title,_ow,stage,_tables))
                Reserve(e.X,e.Y,e.Kind==EventKind.Sprite?4:1);
        var start=field && _project.Start is {Room:null} s && s.Map==id?new PixelPoint(s.X,s.Y):(PixelPoint?)null;
        if(start is {} home)Reserve(home.X,home.Y,1);
        var rock=cave && arch?new int[h,w]:null;
        var walk=new bool[h,w];var free=new bool[h,w];var ids=new Dictionary<int,bool>();
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            int t=ground[y,x];var p=new PixelPoint(x,y);
            if(!ids.TryGetValue(t,out bool flat))
                ids[t]=flat=t>=BookMap.OwnBase?types!=null && t-BookMap.OwnBase<types.Length && types[t-BookMap.OwnBase]==0:
                    t>=0 && t<_tiles.Count && _tiles.Types(t).All(v=>v is 0 or 0x40 or 0x48 or 0x4a or 0x4b);
            var m=marks?.GetValueOrDefault(y<<16|x);
            if(underlay!=null && m is {Terrain:"dungeon:gate"} && t==m.Under)
            {
                // A saved world cave sometimes has solid masonry beneath its
                // second pass. The original foundation can be refaced in place.
                if(rock!=null && !blocked.Contains(p) && upper[y,x]<0)free[y,x]=true;
                m=null;
            }
            if(rock!=null)
            {
                if(!blocked.Contains(p) && route!=p && _project.UpperSolid?.Contains(upper[y,x])!=true)
                    rock[y,x]=RockFace(m,t,upper[y,x],flat);
                // An inset keeps the old upper layer. Never seat a threshold
                // under a canopy marked clearable by the new-region tool.
                if(WorldScenery(m))rock[y,x]=CanopyBlock;
            }
            // A level plateau or a full-width ramp has four floor quadrants.
            // Exclude narrow ledges, crossings with separate paths, the actual
            // trunks, and liftables even when their baked floor is ordinary grass.
            if(m!=null && (m.WaterArt || m.Surface>0 || m.Cascade!=null || m.Design!=null ||
               (m.Ramp || m.Rise>0)))continue;
            // While creating a new region we can clear generated plants
            // beneath a facade. Connectivity still uses the actual ground.
            if(route!=null && arch && !blocked.Contains(p) && WorldScenery(m) &&
                types!=null && m.Under-BookMap.OwnBase<types.Length && types[m.Under-BookMap.OwnBase]==0)
                free[y,x]=true;
            if(!flat || _project.UpperSolid?.Contains(upper[y,x])==true)continue;
            walk[y,x]=true;
            free[y,x]|=!blocked.Contains(p) && upper[y,x]<0 && m?.Stamp==null && m?.Crossing==null &&
                (m==null || m.Terrain is null or "wild:soil" or "auto:path" or "auto:grass");
        }
        foreach(var e in local)
            if((uint)e.X<w && (uint)e.Y<h && e.Pages.Any(p=>p.Priority==EventPriority.Same || p.Trigger==EventTrigger.Touch))
                walk[e.Y,e.X]=false;
        int[,] group=new int[h,w];int best=0,max=0,index=0;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            if(!walk[y,x] || group[y,x]!=0)continue;
            index++;int count=0;
            var q=new Queue<PixelPoint>();
            void Add(int i,int j)
            {
                if((uint)i>=w || (uint)j>=h || !walk[j,i] || group[j,i]!=0)return;
                group[j,i]=index;q.Enqueue(new(i,j));
            }
            Add(x,y);
            while(q.TryDequeue(out var p))
            {
                count++;Add(p.X+1,p.Y);Add(p.X-1,p.Y);Add(p.X,p.Y+1);Add(p.X,p.Y-1);
            }
            if(count>max){max=count;best=index;}
        }
        if(start is {} spawn && (uint)spawn.X<w && (uint)spawn.Y<h && group[spawn.Y,spawn.X]!=0)
            best=group[spawn.Y,spawn.X];
        if(route is {} hub)best=group[hub.Y,hub.X];
        var spots=new HashSet<PixelPoint>();PixelPoint? pick=null;int min=int.MaxValue;
        var site=new DungeonSite(map,key,script,arch,spots,null){Walk=walk,Clear=free,Rock=rock,
            Obstructions=BlockSums(w,h,(x,y)=>!free[y,x] || route==new PixelPoint(x,y) ||
                marks?.GetValueOrDefault(y<<16|x) is {Terrain:"auto:path"} or {Rise:>0} or {Ramp:true}),
            Obstacles=BlockSums(w,h,(x,y)=>!walk[y,x] && !(route!=null && free[y,x]))};
        if(existingDoors!=null)return site;
        for(int y=arch?cave?3:4:1;y<h-3;y++)for(int x=arch?2:1;x<w-(arch?3:1);x++)
        {
            if(best==0 || group[y+(arch?2:3),x]!=best)continue;
            if(rock!=null)
            {
                var door=new PixelPoint(x,y);
                var cut=CutAt(site,door);
                if(cut.Inset)
                {
                    if(group[y+2,x+1]!=best)continue;
                    spots.Add(door);
                    int cost=-100000-cut.Width*256-cut.Rows*50+Math.Abs(2*x+1-w)+Math.Abs(2*y-2-h);
                    if(cost<min){pick=door;min=cost;}
                    continue;
                }
                if(y<4)continue;
            }
            bool clear=true;
            // A walkable ring keeps a building from cutting a trail in two.
            for(int j=arch?-4:-1;j<=(arch?2:3) && clear;j++)
            for(int i=arch?-2:-1;i<=(arch?3:1);i++)
                // A portal changes only its own cell. Harmless flowers and
                // grass around it may remain, provided the entire apron is clear.
                if(!free[y+j,x+i]){clear=false;break;}
            if(!clear)continue;
            // Never bury a trail under the compact arch, either.
            if(arch && !FitsFront(site,new(x,y),4))continue;
            spots.Add(new(x,y));
            int score=Math.Abs(2*x+1-w)+Math.Abs(2*y-2-h)-(arch?(cave?CutAt(site,new(x,y)).Width:BestFront(site,new(x,y)))*64:0);
            if(score<min){pick=new(x,y);min=score;}
        }
        return site with {Suggested=pick};
    }

    // Use the project's own sanctuary doorway and a two-tile doorstep.
    // Both preview and saved map use these same panels.
    private static Task<uint[][]> StoneGate()=>GameEngine.Run(()=>
    {
        int[] ids=[847,848,849,850,856,857,858,859,864,865,866,864];
        var art=ids.Select(i=>Game.Graphics.TilePixels((AreaId)19,i,false)).ToList();
        // Finish the otherwise open cut across the middle of the facade.
        // A low coping follows the arch. Keep its stone and stair colours.
        for(int x=0;x<64;x++)
        {
            int edge=Math.Min(x,63-x),top=edge<3?7-edge:edge<12?4:edge<17?3:edge<21?2:edge<25?1:0;
            for(int y=0;y<top+4;y++)
                art[x/16][y*16+x%16]=(y-top) switch
                {
                    <0=>0u,0=>0xff302030u,1=>0xffd8c8e8u,2=>0xffa088c0u,_=>0xff604058u
                };
        }
        for(int k=0;k<2;k++)
        {
            var step=new uint[256];
            Array.Copy(art[9+k],8*16,step,0,8*16);
            art.Add(step);
        }
        return art.ToArray();
    });
    internal static uint[][] FitGate(Picture ground,PixelPoint p,uint[][] tiles)
    {
        var panels=tiles.Select(t=>t?.ToArray()).ToArray();
        // Let the original ground show through the foot of the steps.
        foreach(var (x,y,i) in Panels(p,FrontWidth(tiles)))
        if(panels[i]!=null)for(int k=0;k<256;k++)
        {
            if(panels[i][k]>>24>=128)continue;
            int j=((y*16+k/16)*ground.Width+x*16+k%16)*4;
            var b=ground.Bgra;
            panels[i][k]=0xff000000u|(uint)(b[j]<<16|b[j+1]<<8|b[j+2]);
        }
        return panels;
    }
    internal static IEnumerable<(int X,int Y,int Index)> Panels(PixelPoint p,int width=4)
    {
        int depth=FrontDepth(width),left=p.X+1-width/2,count=width*depth;
        for(int i=0;i<count;i++)yield return(left+i%width,p.Y-depth+i/width,i);
        yield return(p.X,p.Y,count);yield return(p.X+1,p.Y,count+1);
    }
    private BlendChange StampGates(DungeonSite site,IEnumerable<Facade> facades)
    {
        var own=MainOf(site.Map.Id);
        var field=_project.Map(site.Map.Id);
        var existing=own?.Pictures??new();
        if(field.Tileset!=0 && (existing.Count==0 || own.Types.Length>existing.Count))
            throw new InvalidOperationException("The entrance map’s tileset is incomplete.");
        var extra=new List<uint[]>();var types=new Dictionary<int,int>();
        var ground=(int[,])(_work.GetValueOrDefault(site.Key)??LoadTiles(site.Key)).Clone();
        int h=ground.GetLength(0),w=ground.GetLength(1);
        string depth=$"{site.Key}/0/{w}/{h}";
        var marks=new Dictionary<int,DecorBook.Mark>(_decor.Depth.GetValueOrDefault(depth)??new());
        var upper=UpperOf(site.Key);
        var layers=new List<(int X,int Y,int Tile)>();
        foreach(var f in facades)
        foreach(var (x,y,i) in Panels(f.Door,FrontWidth(f.Art)))
        {
            var (p,art,first)=f;
            bool inset=f.Insets && y<p.Y;
            int old=ground[y,x],type=f.RockMasks!=null?f.RockMasks[i]==0x1111?1:0:i<art.Length-2?1:0;
            var pixels=art[i];
            if(pixels==null)continue;
            int index=-1;
            for(int k=0;k<existing.Count;k++)
                if(own.Types.ElementAtOrDefault(k)==type && pixels.AsSpan().SequenceEqual(existing[k])){index=k;break;}
            if(index<0)for(int k=0;k<extra.Count;k++)
                if(types[existing.Count+k]==type && pixels.AsSpan().SequenceEqual(extra[k])){index=existing.Count+k;break;}
            if(index<0)
            {
                index=existing.Count+extra.Count;
                if(index>=16384)throw new InvalidOperationException("The tileset is full. Choose a portal instead.");
                extra.Add(pixels);types[index]=type;
            }
            int tile=BookMap.OwnBase+index;
            if(inset)layers.Add((x,y,tile));else ground[y,x]=tile;
            var prior=marks.GetValueOrDefault(y<<16|x);
            if(prior?.Terrain=="dungeon:gate" && prior.Stamp=="dungeon:"+first && prior.Tile==old)old=prior.Under;
            marks[y<<16|x]=f.RockMasks!=null?CaveMark(prior,tile,old,p.Y,first,f.RockMasks[i],inset):
                new(tile,p.Y,"dungeon:gate","dungeon:"+first,old);
        }
        var change=PrepareBlend(site.Map.Id,existing,extra,types);
        foreach(var t in layers)upper[t.Y,t.X]=t.Tile;
        _work[site.Key]=ground;_decor.Depth[depth]=marks;
        _drawn.Remove((MapKind.Field,site.Map.Id));_thumbs.Remove((MapKind.Field,site.Map.Id));
        return change;
    }
}
