using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private static string WorldCount(int count,string noun)=>count+" "+(count==1?noun:noun switch
    {
        "enemy"=>"enemies",_=>noun+"s"
    });

    internal sealed record WorldBatch(Continent Plan,List<BookMap> Fields,WorldRequest[] Requests,int Folder);
    // A floor reserves 256 room numbers. On crowded worlds, adjacent villages
    // can use different room numbers on one floor while retaining unique doors.
    private sealed class WorldHomes(string title)
    {
        internal readonly string Title=title;
        internal int Place;
    }
    internal sealed class WorldTally
    {
        internal int Villages,Houses,Caves,Dungeons,Enemies,Skipped;
        internal string Describe()=>$"{WorldCount(Villages,"village")} ({WorldCount(Houses,"building")}), {WorldCount(Caves,"cave")}, "+
            $"{WorldCount(Dungeons,"dungeon")}, {WorldCount(Enemies,"enemy")}. "+
            (Skipped>0?$"{WorldCount(Skipped,"site")} skipped for space. ":"");
    }
    internal WorldTally WorldResult;

    // Stage the new maps in memory while the modal generator owns the editor.
    // The planners operate on the same terrain, events and collision as manual tools.
    // No individual generator can add a journal step during this transaction.
    private async Task<string> CommitGeneratedWorld(string title,WorldBook world,EventBook script,DecorBook decor,
        Dictionary<int,string> sources,List<WorldBatch> batches,Action<string> progress,RoomBook adventureRooms=null)
    {
        var active=batches.Where(b=>b.Requests?.Any(r=>r.Any)==true).ToList();
        bool rooms=adventureRooms!=null || active.Any(b=>b.Requests.Any(r=>r.Interiors));
        if(rooms && _placesBroken)throw new InvalidOperationException("Restore the rooms file before adding villages, caves or dungeons.");
        var parts=new List<string>{"world","book","decor"};
        if(rooms)parts.Add("rooms");
        var step=Begin("Generate "+title,parts,MapNode.None,session:false);
        var original=_open;
        var before=sources.Keys.ToDictionary(id=>id,id=>_tilesetSources.GetValueOrDefault(id));
        var total=new WorldTally();
        try
        {
            _project=world;_book=script;_decor=decor;
            RestoreContinentSheets(sources);
            if(adventureRooms!=null)LoadPlacesJson(adventureRooms.ToJson());
            if(active.Count>0)
            {
                FieldsInTree();
                int Cost(WorldBatch b)=>b.Requests?.Sum(r=>(r.Village?2:0)+(r.Cave?1:0)+(r.Dungeon?1:0))??0;
                int requested=active.Sum(Cost);
                bool groupHomes=rooms && requested>FreeRoomBanks(_places,_book).Count();
                foreach(var batch in active)
                    await PopulateFields(batch,total,progress,groupHomes);
                if(rooms)PlacesInTree();
            }
            foreach(var part in parts)step.After[part]=Capture(part);
            // Village roofs and new entrances append to each field's own sheet.
            // Remember the finished sources, not the initial empty terrain sheets.
            step.Before["continentSheets"]=before;
            step.After["continentSheets"]=sources.Keys.ToDictionary(id=>id,id=>_tilesetSources[id]);
        }
        catch
        {
            RestoreContinentSheets(before);
            foreach(var part in parts)await Put(part,step.Before[part]);
            if(Find(Maps,original.Kind,original.Id) is {} node)await Open(node);
            throw;
        }
        Push(step);
        WorldResult=total;
        return active.Count>0?total.Describe():"";
    }

    private async Task PopulateFields(WorldBatch batch,WorldTally total,Action<string> progress,bool groupHomes)
    {
        var plan=batch.Plan;
        WorldHomes group=null;
        for(int n=0;n<batch.Fields.Count;n++)
        {
            if(groupHomes && n%plan.Columns==0)group=new($"Row {n/plan.Columns+1} · Village interiors");
            var map=batch.Fields[n];
            var request=batch.Requests[n];
            if(!request.Any)continue;
            var hub=plan.Local(n,plan.Hubs[n]);
            var roads=plan.Cells(n).Where(plan.Road.Contains).Select(p=>plan.Local(n,p)).ToHashSet();
            var node=Find(Maps,MapKind.Field,map.Id)??throw new InvalidOperationException("Cannot open "+map.Name);
            progress?.Invoke($"Populating {n+1} / {batch.Fields.Count}   ·   {map.Name}");
            await Open(node);
            if(_open?.Id!=map.Id || _open.Kind!=MapKind.Field || _openPicture==null)
                throw new InvalidOperationException("Cannot read "+map.Name);
            if(request.Village)
            {
                int count=await PlantVillage(request,batch.Folder,roads,group );
                if(count>0)
                {
                    total.Villages++;total.Houses+=count;
                }
                else total.Skipped++;
            }
            foreach(bool cave in new[]{true,false})
            {
                int wantedSites=(cave?request.Cave:request.Dungeon)?1:0;
                for(int s=0;s<wantedSites;s++)
                {
                    if(await PlantAdventure(node,hub,roads,batch.Folder,request,cave))
                    {
                        if(cave)total.Caves++;else total.Dungeons++;
                    }
                    else total.Skipped++;
                }
            }
            int wanted=request.Enemies;
            if(wanted==0)continue;
            bool sea=plan.Geography.Landform==5;
            var reachable=ReachableWorldSites(map,hub,sea);
            if(sea){var origin=plan.Origin(n);reachable.RemoveWhere(p=>plan.Water.Contains(new(p.X+origin.X,p.Y+origin.Y)));}
            reachable.ExceptWith(roads);
            var upper=UpperOf(FieldKey(map.Id));
            reachable.RemoveWhere(p=>p.X<2 || p.Y<2 || p.X>=map.Width-2 || p.Y>=map.Height-2 || upper[p.Y,p.X]>=0);
            // Keep return landings and the central clearing safe even when the
            // project starts elsewhere. Avoid blocking both lanes at a seam.
            void Clear(int x,int y,int radius)=>reachable.RemoveWhere(p=>Math.Max(Math.Abs(p.X-x),Math.Abs(p.Y-y))<=radius);
            Clear(hub.X,hub.Y,2);
            string key=EventBook.FieldKey(map.Id);
            foreach(var ev in _book.Events)
            {
                if(ev.Map==key)Clear(ev.X,ev.Y,3);
                foreach(var cmd in ev.Pages.SelectMany(p=>p.Commands))
                    if(cmd.Op=="transfer" && cmd.Arg(0)==3 && cmd.Arg(1)==map.Id)
                        Clear(cmd.Arg(2),cmd.Arg(3),2);
            }
            var members=PopulateBands(key,reachable,wanted,plan.Geography.Landform==5 && request.Biome==9?7:request.Biome,request.Seed,request.BandSize);
            foreach(var enemy in members)
            {
                enemy.Id=_book.NewEventId();
                _book.Events.Add(enemy);
            }
            total.Enemies+=members.Count;total.Skipped+=wanted-members.Count;
        }
    }

    private HashSet<PixelPoint> ReachableWorldSites(BookMap map,PixelPoint hub,bool allIslands=false)
    {
        var tiles=_work[FieldKey(map.Id)];
        var types=_project.TypesOf(map);
        var seen=new HashSet<PixelPoint>();
        var todo=new Queue<PixelPoint>();
        var stop=_book.Events.Where(e=>e.Map==EventBook.FieldKey(map.Id) &&
            e.Pages.Any(p=>p.Trigger==EventTrigger.Touch || p.Priority==EventPriority.Same))
            .Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
        void Visit(int x,int y)
        {
            PixelPoint p=new(x,y);
            if((uint)x>=map.Width || (uint)y>=map.Height || stop.Contains(p) || seen.Contains(p))return;
            int id=tiles[y,x];
            if(id>=BookMap.OwnBase?types[id-BookMap.OwnBase]!=0:
               id<0 || id>=_tiles.Count || !_tiles.Types(id).All(t=>t is 0 or 0x40 or 0x48 or 0x4a or 0x4b))return;
            seen.Add(p);todo.Enqueue(p);
        }
        Visit(hub.X,hub.Y);
        if(allIslands)for(int y=0;y<map.Height;y++)for(int x=0;x<map.Width;x++)Visit(x,y);
        while(todo.TryDequeue(out var p))
        {
            Visit(p.X+1,p.Y);Visit(p.X-1,p.Y);Visit(p.X,p.Y+1);Visit(p.X,p.Y-1);
        }
        return seen;
    }

    private async Task<int> PlantVillage(WorldRequest request,int folder,HashSet<PixelPoint> roads,WorldHomes group)
    {
        int floors=FreeRoomBanks(_places,_book).Take(3).Count();
        if(group?.Place>0)floors+=_places.Place(group.Place).Floors.Count;
        if(floors==0)return 0;
        var tool=new ShapeWindow(this,village:true);
        try
        {
            tool.VillageHeight.SelectedIndex=Math.Min(floors,2)-1;
            tool.WildSeed.Value=request.Seed;
            tool.VillageCount.Value=3+request.Seed%3;
            tool.VillageTheme.SelectedIndex=request.Biome switch{8 or 4 or 5=>0,2 or 3 or 6=>2,_=>1};
            tool.Streets.SelectedIndex=request.Biome switch{2 or 3 or 6=>1,1 or 4 or 5=>2,_=>request.Seed%3};
            tool.ClearSite.IsChecked=true;
            tool.MakeHomes.IsChecked=true;
            tool.VillageShop.IsChecked=request.Residents;
            tool.People.IsChecked=request.Residents;
            await tool.Pending;
            if(!tool.ApplyButton.IsEnabled || tool.VillageDoors.Count==0 || tool.HomeLots.Count==0)return 0;
            if(roads.Any(p=>tool.Output.TryGetValue(p,out var mark) && mark.Design!=null))return 0;
            InteriorEdit homes;
            // A village whose houses find no room is skipped, not the whole world.
            try{homes=await PlanHomes(tool,group);}
            catch(InvalidOperationException){return 0;}
            var blend=PrepareBlend(tool);
            if(blend.After!=null)RestoreSheet(blend.After);
            var before=_places.Places.Select(p=>p.Id).ToHashSet();
            _book=EventBook.FromJson(homes.AfterBook);LoadPlacesJson(homes.AfterRooms);
            foreach(var place in _places.Places.Where(p=>!before.Contains(p.Id)))
            {
                place.Folder=folder;
                if(group!=null)group.Place=place.Id;
            }
            var marks=_decor.Depth[DepthKey];
            foreach(var (p,m) in tool.Output)
            {
                marks[p.Y<<16|p.X]=m;
                _work[OpenKey][p.Y,p.X]=m.Tile;
            }
            var upper=UpperOf(OpenKey);
            foreach(var (p,id) in tool.Canopy)upper[p.Y,p.X]=id;
            return tool.VillageDoors.Count;
        }
        finally{tool.Close();}
    }
}
