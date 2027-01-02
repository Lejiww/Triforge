using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

// Store topology independently of folder and display name. The two planes
// have different groups even where their coordinates coincide.
internal sealed record RegionAddress(int Group,int Column,int Row,bool Open,int District=0,int Route=0,int Stage=0,bool Sea=false);

internal sealed class OpenBorders
{
    internal readonly record struct Landing(int Map,int X,int Y,bool Swim=false);
    internal readonly Dictionary<(int map,Facing side,int along),Landing> Paths=new();
    private static readonly Dictionary<ModWorld,int> Origins=new();
    private static OpenBorders _active;
    internal static IEnumerable<(int From,int To)> Neighbors() =>
        _active==null ? [] : _active.Paths.Select(p=>(p.Key.map,p.Value.Map)).Distinct();
    // Keep the existing terrain samples for distant feet. Event bodies and
    // opened road gates are evaluated separately because they can move/change.
    private readonly Dictionary<int,Func<int,int,int>> _ground=new();
    internal bool Walkable(int map,int x,int y)=>_ground.TryGetValue(map,out var sample) && sample(x,y)>=0;
    internal static bool Floor(int map,int x,int y)=>_active?.Walkable(map,x,y)==true;
    private readonly Dictionary<int,RegionAddress> _grid=new();

    // A new region must first be reached by the tool route. Discovering it
    // opens matched dry borders throughout that band on both planes.
    internal static void Arrived(string map)
    {
        if(_active==null || !map.StartsWith("map:") ||
            !int.TryParse(map.AsSpan(4),System.Globalization.NumberStyles.HexNumber,null,out var id) ||
            !_active._grid.TryGetValue(id,out var address) || address.Route==0 || address.Stage<=0)return;
        string key="Roads.Reached."+address.Route;
        var file=ModLoader.CoreFileData;
        if(file.Get(key,0)<address.Stage)file.Set(key,address.Stage);
    }
    internal bool Unlocked(int map,int reached)=>!_grid.TryGetValue(map,out var a) ||
        a.Route==0 || a.Stage<=reached;

    internal static Dictionary<int,RegionAddress> Addresses(WorldBook world,EventBook events)
    {
        var result=world.Maps.Where(m=>m.Region!=null).ToDictionary(m=>m.Id,m=>m.Region);
        // Older releases recorded the grid in the region titles and the
        // generated two-way road graph. Require both before inferring links.
        var roads=events.Events.Where(e=>e.Name?.StartsWith("Road · ",StringComparison.Ordinal)==true)
            .Select(e=>(e.Map,command:e.Pages.LastOrDefault()?.Commands.FirstOrDefault()))
            .Where(r=>r.command?.Op=="transfer" && r.command.Arg(0)==3)
            .Select(r=>(r.Map,to:r.command.Arg(1))).ToHashSet();
        foreach(var folder in world.Maps.Where(m=>m.Region==null && m.Folder>0).GroupBy(m=>m.Folder))
        {
            var fields=folder.Where(m=>m.Name is {Length:>=5} s && s[0] is >= 'A' and <= 'Z' &&
                s[1] is >= '1' and <= '9' && s.Substring(2,3)==" · " &&
                roads.Any(r=>r.Map==EventBook.FieldKey(m.Id) && roads.Contains((EventBook.FieldKey(r.to),m.Id))))
                .ToList();
            if(fields.Count<2 || fields.Select(m=>m.Name[..2]).Distinct().Count()!=fields.Count)continue;
            int group=fields.Min(m=>m.Id);
            foreach(var m in fields)result[m.Id]=new(group,m.Name[0]-'A',m.Name[1]-'1',true);
        }
        return result;
    }

    internal static void Load(WorldBook world,EventBook events,FieldTerrain.Book terrain)
    {
        Origins.Clear();
        RegionScroll.Load(world,Addresses(world,events));
        var floor=new Dictionary<int,bool>();
        var water=new Dictionary<int,bool>();
        bool Native(int tile)
        {
            if(!floor.TryGetValue(tile,out bool ok))
                floor[tile]=ok=tile>=0 && tile<Game.World.Overworld.Map16Count &&
                    Game.World.Overworld.Map16Behaviors(tile).All(a=>a is 0 or 4);
            return ok;
        }
        bool NativeWater(int tile)
        {
            if(!water.TryGetValue(tile,out bool ok))water[tile]=ok=tile>=0&&tile<Game.World.Overworld.Map16Count&&Game.World.Overworld.Map16Behaviors(tile).All(a=>a==8);
            return ok;
        }
        _active=Build(world,events,terrain,Native,actors:true,nativeWater:NativeWater);
        foreach(var map in world.Maps)
            if(WorldBook.WorldOf(map.Id) is {} w)Origins[w]=map.Id;
    }

    internal static OpenBorders Build(WorldBook world,EventBook events,FieldTerrain.Book terrain,Func<int,bool> native=null,bool actors=false,Func<int,bool> nativeWater=null)
    {
        var routes=new OpenBorders();
        var grid=Addresses(world,events);
        foreach(var (id,address) in grid)routes._grid[id]=address;
        var positions=grid.Where(k=>k.Value.Open).GroupBy(k=>(k.Value.Group,k.Value.Column,k.Value.Row))
            .Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>world.Map(g.Single().Key));
        var banned=new HashSet<(string,int,int)>();
        foreach(var ev in events.Events)
        {
            if(ev.Pages.Any(p=>p.Trigger==EventTrigger.Touch || p.Priority==EventPriority.Same))
                banned.Add((ev.Map,ev.X,ev.Y));
        }
        var samples=new Dictionary<int,Func<int,int,int>>();
        var seaSamples=new Dictionary<int,Func<int,int,bool>>();
        var villages=actors?events.Events.Where(e=>e.Name?.StartsWith("Enter · ")==true)
            .Select(e=>e.Map).ToHashSet():null;
        foreach(var map in actors ? world.Maps.Where(m=>grid.ContainsKey(m.Id) || villages.Contains(EventBook.FieldKey(m.Id))) : positions.Values.AsEnumerable())
        {
            var types=world.TypesOf(map);
            if(string.IsNullOrEmpty(map.Tiles) || map.Tiles=="area")continue;
            var lower=map.GetTiles();
            var upper=BookUpper.Decode(map.Upper,lower.Length);
            var key=EventBook.FieldKey(map.Id);
            var marks=terrain?.Depth?.GetValueOrDefault($"{0x100000+map.Id}/0/{map.Width}/{map.Height}");
            int Sample(int x,int y)
            {
                if((uint)x>=map.Width || (uint)y>=map.Height)return -1;
                int cell=y*map.Width+x,tile=lower[cell];
                if(upper[cell]>=0 && world.UpperSolid?.Contains(upper[cell])==true)return -1;
                var mark=marks?.GetValueOrDefault(y<<16|x);
                if(mark?.Tile!=tile)mark=null;
                if(mark?.Terrain is "auto:lake" or "dark:pool" or "dungeon:gate" || mark?.Surface>0 ||
                    mark?.Crossing!=null || mark?.Cascade!=null)return -1;
                int id=tile-BookMap.OwnBase;
                if(id>=0)
                {
                    if(types==null || id>=types.Length || types[id] is not (0 or 4))return -1;
                }
                else if(native?.Invoke(tile)!=true)return -1;
                return mark?.Rise??0;
            }
            samples[map.Id]=(x,y)=>banned.Contains((key,x,y))?-1:Sample(x,y);
            if(grid.TryGetValue(map.Id,out var address)&&address.Sea)seaSamples[map.Id]=(x,y)=>{
                if((uint)x>=map.Width||(uint)y>=map.Height||banned.Contains((key,x,y)))return false;
                int cell=y*map.Width+x,tile=lower[cell];
                if(upper[cell]>=0&&world.UpperSolid?.Contains(upper[cell])==true)return false;
                var m=marks?.GetValueOrDefault(y<<16|x);
                if(m?.Tile==tile&&m.Surface==0x8888&&m.Crossing==null&&m.Cascade==null)return true;
                return nativeWater?.Invoke(tile)==true;
            };
            if(actors)routes._ground[map.Id]=Sample;
        }
        foreach(var (address,a) in positions)
        foreach(bool east in new[]{true,false})
        {
            var (group,col,row)=address;
            if(!positions.TryGetValue((group,col+(east?1:0),row+(east?0:1)),out var b) ||
                grid[a.Id].District!=grid[b.Id].District || !samples.TryGetValue(a.Id,out var atA) ||
                !samples.TryGetValue(b.Id,out var atB))continue;
            int length=east?Math.Min(a.Height,b.Height):Math.Min(a.Width,b.Width);
            for(int i=east?2:1;i<length-1;i++)
            {
                int x=east?a.Width-1:i,y=east?i:a.Height-1;
                int u=east?0:i,v=east?i:0;
                int dx=east?1:0,dy=east?0:1;
                // Include a full tile inside both fields. An exit is only
                // published when the same lane also works in reverse.
                int z=atA(x,y);
                if(z<0 || atB(u,v)!=z || atA(x-dx,y-dy)!=z || atB(u+dx,v+dy)!=z)
                {
                    if(!seaSamples.TryGetValue(a.Id,out var seaA)||!seaSamples.TryGetValue(b.Id,out var seaB)||
                        !seaA(x,y)||!seaA(x-dx,y-dy)||!seaB(u,v)||!seaB(u+dx,v+dy)||(!east&&!seaB(u,2)))continue;
                    routes.Paths[(a.Id,east?Facing.Right:Facing.Down,i)]=new(b.Id,u+dx,v+2*dy,true);
                    routes.Paths[(b.Id,east?Facing.Left:Facing.Up,i)]=new(a.Id,x-dx,y-dy,true);
                    continue;
                }
                // The actor origin is 16px above the feet. Arriving with
                // origin Y=0 can wrap to 65535 on an immediate turn north.
                if(!east && atB(u,2)!=z)continue;
                routes.Paths[(a.Id,east?Facing.Right:Facing.Down,i)]=new(b.Id,u+dx,v+2*dy);
                routes.Paths[(b.Id,east?Facing.Left:Facing.Up,i)]=new(a.Id,x-dx,y-dy);
            }
        }
        return routes;
    }

    internal static bool Leave(ModWorld from,Facing side,int x,int y)
    {
        if(_active==null || !Origins.TryGetValue(from,out int id) || MapEventRunner.Instance.Holding || RegionScroll.Walking)return false;
        int along=(side is Facing.Left or Facing.Right?y:x)>>4;
        if(!_active.Paths.TryGetValue((id,side,along),out var p) || WorldBook.WorldOf(p.Map) is not {} to)return false;
        if(_active._grid.TryGetValue(p.Map,out var dest) && dest.Route!=0 &&
            !_active.Unlocked(p.Map,ModLoader.CoreFileData.Get("Roads.Reached."+dest.Route,0)))return false;
        if(p.Swim&&(Game.Memory.link_item_flippers==0||Game.Memory.link_player_handler_state!=4))return false;
        if(!RegionScroll.Start(from,to,side,p.X,p.Y,false,p.Swim))
            Game.World.ModWorlds.CrossBorder(to,to.AddExit(0,p.X,p.Y-1),side);
        return true;
    }
}
