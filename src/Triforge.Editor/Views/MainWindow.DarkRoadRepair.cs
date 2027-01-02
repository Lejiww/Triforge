using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Paired continents plan their own exits. Only legacy, separately generated
    // counterparts inherit the Light World coordinates.
    private DecorBook.Pair RetrofitPair(int id)=>_decor.WorldPairs?.Find(p=>
        (p.Light==id || p.Dark==id) && _project.Map(p.Light)?.Region!=null &&
        _project.Map(p.Dark) is {Region:null});

    private async Task ReviewDarkRoads(int id)
    {
        if(_painting || _committingPaint || Shapes!=null || _bookBroken || _worldBroken)return;
        try
        {
            var result=PlanDarkRoadRepair(id);
            if(result.Count==0){await Dialogs.Ask(this,"Dark World roads",result.Message,"Close");return;}
            if(await Dialogs.Ask(this,"Dark World roads",result.Message,"Restore roads","Cancel")==0)
                await ApplyDarkRoadRepair(result.Book);
        }
        catch(Exception e){await Dialogs.Ask(this,"Dark World roads",e.Message,"Close");}
    }

    internal async Task ApplyDarkRoadRepair(EventBook book)
    {
        var step=Begin("Restore Dark World roads",["book"],MapNode.None,session:false);
        _book=book;
        try { await Refresh(step,false); }
        catch { await Revert(step);await Refresh(step,true);throw; }
        End(step);
    }

    private HashSet<PixelPoint> ReachableRoadTiles(DecorBook.Pair pair,BookMap map)
    {
        int id=map.Id,key=FieldKey(id);
        var ground=_work.GetValueOrDefault(key)??LoadTiles(key);
        var top=UpperOf(key);
        var types=_project.TypesOf(map);
        var marks=_decor.Depth.GetValueOrDefault($"{key}/0/{map.Width}/{map.Height}");
        var blocked=_book.Events.Where(e=>e.Map==EventBook.FieldKey(id)).Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
        var seen=new HashSet<PixelPoint>();
        var entry=_book.Events.FirstOrDefault(e=>e.Id==pair.Outbound && e.Map==EventBook.FieldKey(pair.Light))?
            .Pages.SelectMany(p=>p.Commands).FirstOrDefault(c=>c.Op=="transfer" && c.Arg(0)==3 && c.Arg(1)==id);
        if(entry==null || types==null || marks==null)return seen;
        var queue=new Queue<PixelPoint>();
        queue.Enqueue(new(entry.Arg(2),entry.Arg(3)));
        while(queue.TryDequeue(out var p))
        {
            int x=p.X,y=p.Y;
            if((uint)x>=map.Width || (uint)y>=map.Height || seen.Contains(p) || blocked.Contains(p))continue;
            int tile=ground[y,x],t=tile-BookMap.OwnBase;
            if((uint)t>=types.Length || types[t]!=0 || _project.UpperSolid?.Contains(top[y,x])==true ||
               !marks.TryGetValue(y<<16|x,out var m) || m.Tile!=tile || m.Surface>0 ||
               m.Rise>0 || m.Crossing!=null || m.Terrain is "auto:lake" or "dark:pool")continue;
            seen.Add(p);
            queue.Enqueue(new(x+1,y));queue.Enqueue(new(x-1,y));queue.Enqueue(new(x,y+1));queue.Enqueue(new(x,y-1));
        }
        ReservePortalAccess(id,blocked);
        seen.ExceptWith(blocked);
        return seen;
    }

    internal (EventBook Book,int Count,string Message) PlanDarkRoadRepair(int id)
    {
        var book=EventBook.FromJson(_book.ToJson());
        int folder=_project.Map(RetrofitPair(id).Dark).Folder;
        var pairs=_decor.WorldPairs.Where(p=>RetrofitPair(p.Dark)!=null && _project.Map(p.Dark).Folder==folder);
        var made=new Dictionary<int,BookMap>();
        var seeds=new Dictionary<int,Continent>();
        var reachable=new Dictionary<int,HashSet<PixelPoint>>();
        foreach(var pair in pairs)
        {
            var dark=made[pair.Light]=_project.Map(pair.Dark);
            seeds[pair.Light]=new Continent(1,1,0,dark.Width,dark.Height);
            reachable[pair.Light]=ReachableRoadTiles(pair,dark);
        }
        var preview=new List<string>();
        int count=0,skipped=0;
        foreach(var link in TwinRoads(book,seeds).GroupBy(r=>(Math.Min(r.From,r.To),Math.Max(r.From,r.To))))
        {
            var a=made[link.Key.Item1];var b=made[link.Key.Item2];
            bool HasExit(int from,int to)=>book.Events.Any(e=>e.Map==EventBook.FieldKey(from) &&
                e.Pages.SelectMany(p=>p.Commands).Any(c=>c.Op=="transfer" && c.Arg(0)==3 && c.Arg(1)==to));
            if(HasExit(a.Id,b.Id) || HasExit(b.Id,a.Id))continue;
            if(link.Count()!=4 || link.Count(r=>r.From==link.Key.Item1)!=2 ||
                link.DistinctBy(r=>(r.From,r.E.X,r.E.Y)).Count()!=4 ||
                link.Any(r=>!reachable[r.From].Contains(new(r.E.X,r.E.Y)) ||
                    !reachable[r.To].Contains(new(r.C.Arg(2),r.C.Arg(3)))))
            {skipped++;continue;}
            AddTwinRoads(link,book,made);count+=4;
            preview.Add(a.Name+" <-> "+b.Name);
        }
        return (book,count,$"{count} road events to restore in this folder. Existing links and terrain stay unchanged. Skipped {skipped} incomplete or blocked links.\n"+string.Join("\n",preview));
    }
}
