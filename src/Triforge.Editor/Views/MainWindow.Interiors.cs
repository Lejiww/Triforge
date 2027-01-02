using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed record InteriorLot(string Stamp,int Door,int Front,int Kind,int Floors,int Finish,int Home,
        bool Populate=false,bool OnlyPeople=false);
    private sealed record InteriorEdit(string BeforeRooms,string AfterRooms,string BeforeBook,string AfterBook,List<int> Rooms);

    private IEnumerable<(string Caption,MapKind Kind,int Id)> HomeLinks(int room)
    {
        if(_book==null)return [];
        string map=EventBook.MapKey(true,room);
        return _book.Events.Where(e=>e.Map==map && e.Pages.Count==1 && e.Pages[0].Commands.Count==1)
            .Select(e=>(e.Name,Command:e.Pages[0].Commands[0]))
            .Where(p=>p.Command.Op=="transfer" &&
                (p.Command.Arg(0)==2 && (p.Name.StartsWith("Up · ") || p.Name.StartsWith("Down · ")) ||
                 (p.Command.Arg(0) is 0 or 3) && p.Name.StartsWith("Leave · ")))
            .Select(p=>(p.Command.Arg(0)!=2?"Outside":p.Name.StartsWith("Up · ")?"Upstairs":"Downstairs",
                p.Command.Arg(0) switch {3=>MapKind.Field,0=>MapKind.Area,_=>MapKind.Room},p.Command.Arg(1))).Distinct();
    }
    private bool HasHomeLinks(int room)=>HomeLinks(room).Any();
    private Control HomeNavigation(int room)
    {
        var row=new StackPanel {Orientation=Orientation.Horizontal,Spacing=4,Margin=new Thickness(4,0,4,4)};
        foreach(var link in HomeLinks(room))
        {
            var b=new Button{Content=link.Caption,FontSize=13};
            b.Click+=(_,_)=>Select(Find(Maps,link.Kind,link.Id));
            row.Children.Add(b);
        }
        return row;
    }

    // Build against copies. A full room bank or an occupied threshold must
    // never leave a partial village, a dangling event or a cleared field.
    private async Task<InteriorEdit> PlanHomes(ShapeWindow win,WorldHomes group=null)
    {
        if(_placesBroken || _bookBroken)throw new InvalidOperationException("Restore the project's room and event files first.");
        var source=_open;
        long revision=Position;
        string prior=RoomsJson(),script=_book.ToJson(),field=EventBook.FieldKey(_open.Id);
        var rooms=RoomBook.FromJson(prior);
        var events=EventBook.FromJson(script);
        var touched=new List<int>();
        var links=new Dictionary<string,int>();
        var scripted=ScriptRoomIds(events);
        var layouts=rooms.Rooms.Select(r=>r.Data).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var places=new List<BookPlace>();
        string title=group?.Title??_open.Name+" · Interiors";
        if(group?.Place>0)places.Add(rooms.Place(group.Place)??throw new InvalidOperationException("Missing village interiors."));
        if(group==null && _decor.Depth.TryGetValue(DepthKey,out var known))
            foreach(int id in known.Values.Select(m=>m.Design?.Home??0).Where(n=>n>0).Distinct())
                if(rooms.Room(id) is {} r && rooms.Place(r.Place) is {} p && !places.Contains(p))places.Add(p);
        BookFloor Floor(BookPlace place,int index)
        {
            if(place.Floors.FirstOrDefault(f=>f.Floor==index) is {} have)return have;
            int bank=FreeRoomBanks(rooms,events).FirstOrDefault(-1);
            if(bank<0)throw new InvalidOperationException("There is no free room bank. Try a smaller village, or switch off With rooms inside.");
            var f=new BookFloor{Floor=index,Bank=bank};
            place.Floors.Add(f);return f;
        }
        (BookPlace place,int number) Allocate()
        {
            foreach(var p in places)
            {
                var used=rooms.Rooms.Where(r=>r.Place==p.Id).Select(r=>r.Id&255).ToHashSet();
                for(int i=0;i<256;i++)
                    if(!used.Contains(i) && !p.Floors.Any(f=>scripted.Contains((f.Bank<<8)|i)))return (p,i);
            }
            int id=Math.Max(rooms.NextPlaceId,rooms.Places.Select(p=>p.Id).DefaultIfEmpty(0).Max()+1);
            var place=new BookPlace {Id=id,Name=places.Count==0?title:$"{title} {places.Count+1}",Kind=Triforge.Modding.PlaceKind.House};
            rooms.NextPlaceId=id+1;rooms.Places.Add(place);places.Add(place);
            return (place,0);
        }
        void Transfer(string map,int x,int y,string name,int type,int target,int tx,int ty)
        {
            if(events.Events.Any(e=>e.Map==map && e.X==x && e.Y==y))
                throw new InvalidOperationException("The doorway already has an event. Move it first.");
            var ev=new ScriptEvent{Id=events.NewEventId(),Name=name,Map=map,X=x,Y=y};
            ev.Pages[0].Priority=EventPriority.Below;
            ev.Pages[0].Trigger=EventTrigger.Touch;
            ev.Pages[0].Commands.Add(new EventCommand("transfer",null,type,target,tx,ty,type==3?2:1,1));
            events.Events.Add(ev);
        }
        int cottages=0;
        foreach(var h in win.HomeLots.OrderBy(v=>v.Floors))
        {
            var old=h.Home==0?null:rooms.Room(h.Home);
            if(h.Home!=0 && old==null && h.Floors>0)throw new InvalidOperationException("The linked ground floor is missing.");
            if(h.Floors==0)
            {
                // Keep authored rooms. Only detach the matching field links.
                events.Events.RemoveAll(e=>e.Map==field && e.Y==h.Front && (e.X==h.Door || e.X==h.Door+1) &&
                    e.Pages.Count==1 && e.Pages[0].Commands.Count==1 && e.Pages[0].Commands[0] is {Op:"transfer"} c &&
                    c.Arg(0)==2 && c.Arg(1)==h.Home && e.Name.StartsWith("Enter · ",StringComparison.Ordinal));
                continue;
            }
            if(h.OnlyPeople){links[h.Stamp]=h.Home;continue;}
            var (place,spot)=old==null?Allocate():(rooms.Place(old.Place),old.Id&255);
            if(place==null)throw new InvalidOperationException("The linked place is missing.");
            string kind=h.Kind switch {1=>"Shop",2=>"Castle",3=>"Temple",_=>h.Finish==2?"Lodge":"House"};
            var dedication=h.Kind==3 && h.Home==0?win.TempleTheme:null;
            if(dedication!=null)kind=dedication.Name;
            string prefix=group==null?"":source.Name.Split(' ')[0]+" · ";
            string name=old?.Name??$"{prefix}{kind} {spot+1:00}";
            int[] ids=Enumerable.Range(0,h.Floors).Select(n=>(Floor(place,n).Bank<<8)|spot).ToArray();
            links[h.Stamp]=ids[0];
            for(int floor=0;floor<h.Floors;floor++)
            {
                int id=ids[floor];
                var line=rooms.Room(id);
                int choice=win.HomePlanIndex;
                int sample=spot+win.HomeVariation;
                int surface=win.HomeFloor.SelectedIndex;
                bool fresh=line==null;
                HomePassages passages=null;
                RoomShape Layout(int n,byte material)
                {
                    int plan=win.HouseLayout.SelectedIndex;
                    var result=FurnishHome(h.Kind,h.Finish,n,floor,material,choice,surface,plan!=1);
                    passages=PartitionHome(result,h.Kind,h.Finish,n,floor,plan,win.RoomAccess.SelectedIndex);
                    return result;
                }
                RoomShape shape;
                byte[] header;
                var others=new List<int>();
                if(line==null)
                {
                    int look=InteriorLook(h.Kind,spot,floor);
                    header=NewHeader(_props.Header(look));
                    shape=Layout(sample,_ro.Get(look).FloorByte);
                    line=new BookRoom{Id=id,Place=place.Id,Floor=floor,Name=floor==0?name:$"{name} {floor+1}F"};
                    rooms.Rooms.Add(line);
                    if(dedication!=null)
                    {
                        line.Relief=new RoomRelief(dedication.Motif,[18+64*5,26+64*5,36+64*5,44+64*5],dedication.Warped);
                    }
                }
                else
                {
                    if(old==null || line.Place!=place.Id || line.Floor!=floor)throw new InvalidOperationException("A room occupies this floor already.");
                    header=Convert.FromHexString(line.Header);
                    shape=RoomShape.Decode(Convert.FromHexString(line.Data),0,out _);
                    var stairs=shape.Objects.SelectMany(t=>t).Where(IsHouseStair).ToList();
                    if(stairs.Any(s=>!HouseStairs(h.Kind).Contains(s)))
                        throw new InvalidOperationException("Custom stairs were found. Keep this building's height or edit its rooms first.");
                    // The stairs added by hand come after the house's own.
                    for(int slot=stairs.Count+1;slot<=4;slot++)
                        others.Add(line.TravelHigh[slot]<0?-1:line.TravelHigh[slot]<<8|header[9+slot]);
                    foreach(var layer in shape.Objects)layer.RemoveAll(IsHouseStair);
                }
                var pair=HouseStairs(h.Kind);
                // The original stair sprites can be solid on some tilesets.
                // Trigger on either half of the landing, outside the solid step.
                string map=EventBook.MapKey(true,id);
                int centre=HomeWidth(h.Kind)/4,bottom=HomeHeight(h.Kind)/2-6;
                events.Events.RemoveAll(e=>e.Map==map && (e.X==centre-1 || e.X==centre) &&
                    (e.Y==6 || e.Y==bottom) && e.Pages.Count==1 && e.Pages[0].Commands.Count==1 &&
                    e.Pages[0].Commands[0] is {Op:"transfer"} c && c.Arg(0)==2 && (c.Arg(1)&255)==spot &&
                    (e.Name.StartsWith("Up · ",StringComparison.Ordinal) || e.Name.StartsWith("Down · ",StringComparison.Ordinal)));
                for(int x=centre-1;x<=centre;x++)
                {
                    if(floor+1<h.Floors)Transfer(map,x,6,"Up · "+name,2,ids[floor+1],x,bottom-2);
                    if(floor>0)Transfer(map,x,bottom,"Down · "+name,2,ids[floor-1],x,8);
                }
                var steps=new List<RoomObject>();
                if(floor+1<h.Floors)steps.Add(pair[0]);
                if(floor>0)steps.Add(pair[1]);
                shape.Objects[0].InsertRange(0,steps);
                // Repeated blocks can have the same finishes and floor count.
                // Compare actual object streams, not just names or room IDs.
                if(fresh)
                {
                    for(int variant=1;variant<=128 && layouts.Contains(Convert.ToHexString(shape.Encode(out _)));variant++)
                    {
                        shape=Layout(sample+variant,shape.FloorByte);
                        shape.Objects[0].InsertRange(0,steps);
                    }
                }
                if(fresh && passages!=null)line.Relief=(line.Relief??new RoomRelief("home",[])) with {Home=passages};
                if(others.Skip(4-steps.Count).Any(to=>to>=0))
                    throw new InvalidOperationException("A room has four stairs at most. Keep this building's height or edit its rooms first.");
                for(int slot=1;slot<=4;slot++)
                {
                    int to=slot>steps.Count?(slot-steps.Count<=others.Count?others[slot-steps.Count-1]:-1):RoomObjectBytes.Id(steps[slot-1])==0x2d?ids[floor+1]:ids[floor-1];
                    line.TravelHigh[slot]=to<0?-1:to>>8;
                    header[9+slot]=(byte)Math.Max(to,0);
                }
                if(fresh && floor==0 && h.Kind==1 && h.Populate)
                    PrepareStorefront(header);
                line.Header=Convert.ToHexString(header);
                line.Data=Convert.ToHexString(shape.Encode(out _));
                layouts.Add(line.Data);
                touched.Add(id);
            }
            if(old==null)
            {
                int x=HomeWidth(h.Kind)/4,y=HomeHeight(h.Kind)/2-4;
                for(int k=0;k<2;k++)
                {
                    Transfer(field,h.Door+k,h.Front,"Enter · "+name,2,ids[0],x,y-2);
                    Transfer(EventBook.MapKey(true,ids[0]),x-1+k,y,"Leave · "+name,3,_open.Id,h.Door+k,h.Front+1);
                }
            }
        }
        foreach(var h in win.HomeLots.Where(l=>l.Populate && l.Floors>0))
        {
            int id=links[h.Stamp];
            await PopulateHouse(win,events,rooms.Room(id),h,field);
            if(_open!=source || Position!=revision || _painting || Shapes!=null && Shapes!=win)
                throw new InvalidOperationException("The map changed meanwhile. Make the village's preview again.");
            if(!touched.Contains(id))touched.Add(id);
        }
        if(_open!=source || Position!=revision || _painting || Shapes!=null && Shapes!=win)
            throw new InvalidOperationException("The map changed meanwhile. Make the village's preview again.");
        foreach(var (p,m) in win.Output.ToArray())
            if(m.Design!=null && links.TryGetValue(m.Stamp,out int home))
                win.Output[p]=m with {Design=m.Design with {Home=home}};
        return new(prior,rooms.ToJson(),script,events.ToJson(),touched);
    }

    private void CommitHomes(Step step,InteriorEdit edit)
    {
        step.Before["book"]=edit.BeforeBook;step.After["book"]=edit.AfterBook;
        step.Before["rooms"]=edit.BeforeRooms;step.After["rooms"]=edit.AfterRooms;
        _book=EventBook.FromJson(edit.AfterBook);
        if(edit.BeforeRooms!=edit.AfterRooms)LoadPlacesJson(edit.AfterRooms);
        foreach(int room in edit.Rooms)step.Maps.Add((MapKind.Room,room));
        step.Label="Buildings and their rooms";
    }

    internal static int InteriorLook(int kind,int number,int floor)=>kind switch
    {
        2=>0x51,3=>0x12,1 when floor==0=>0x103,
        _=>((number+floor)%3) switch {1=>0x102,2=>0x108,_=>0x104}
    };
    private static int HomeWidth(int kind)=>kind is 2 or 3?64:32;
    private static int HomeHeight(int kind)=>kind==2?64:32;
    private static bool IsHouseStair(RoomObject o)=>RoomObjectBytes.Family(o)==2 && RoomObjectBytes.Id(o) is 0x2d or 0x2e;
    private static RoomObject[] HouseStairs(int kind)
    {
        int x=HomeWidth(kind)/2-2;
        return [RoomObjectBytes.Make(2,0x2d,x,7),RoomObjectBytes.Make(2,0x2e,x,HomeHeight(kind)-11)];
    }

    // Keep the wall decorations, the central carpet and the exit mat. The
    // left bay receives saved furniture, the right stays a route to the wing.
    internal static void ClearCottage(RoomShape shape)
    {
        shape.Objects[0].RemoveAll(o=>o.Y>=8 && (o.X<13 || o.X>=19) && o.X<28 &&
            !(o.Y==24 && o.X is 11 or 19 && RoomObjectBytes.Family(o)==3 && RoomObjectBytes.Id(o)==0x2f) &&
            !(RoomObjectBytes.Family(o)==1 && o.B2==0xc0));
    }

    internal static RoomShape FurnishHome(int kind,int finish,int number,int floor,byte floorByte,int choice=0,int surface=0,bool passage=false)
    {
        int width=HomeWidth(kind),height=HomeHeight(kind),mid=width/2;
        var s=new RoomShape{FloorByte=floorByte,LayoutByte=(byte)(kind==2?28:kind==3?16:0)};
        var a=s.Objects[0];
        if(width<64)RoomTemplates.Ceiling(a,32,0,32,32);
        if(height<64)RoomTemplates.Ceiling(a,0,32,64,32);
        void Put(int f,int id,int x,int y,int sx=0,int sy=0)=>a.Add(RoomObjectBytes.Make(f,id,x,y,sx,sy));
        // The central aisle runs between two reserved landings. Furniture
        // stays on the side walls. The lower mat is the two-cell exit.
        int seed=number*13+floor*7+finish*3;
        // Choose the furnishing plan separately from the roof and the room
        // palette so neighbouring houses needn't share a floor plan.
        int motif=(number+5*floor+finish)%8;
        if(floor==0)
        {
            Put(1,0xc5,mid-2,height-10);
            Put(3,0x2f,mid-5,height-8);Put(3,0x2f,mid+3,height-8);
        }
        if(kind<2)
        {
            int style=RoomStyle(number,finish,floor,choice);
            // The upper nibble is the second layer's original floor.
            int material=surface>0?HomeFloors[surface-1].Code:style switch{
                3=>floor==0?2:3,5=>7,6=>floor==0?9:2,7=>floor==0?2:3,_=>3};
            s.FloorByte=(byte)((floorByte&0xf0)|material);
            DressHome(a,kind,finish,number,floor,style,passage:passage);
        }
        else if(kind==3)
        {
            foreach(var prop in HomeKits[floor==1?"Jade runner":"Indigo runner"].Parts)a.Add(prop.At(29,11));
            int offset=motif%3;
            foreach(int x in new[]{8+offset,19+offset,39-offset,50-offset})
            {
                if(floor!=2)Put(2,0x3e,x,13);
                if(floor!=1)Put(2,0x3e,x,18+motif%2);
                if(floor>0)Put(1,0x3d,x+2,floor==1?18:13);
            }
            foreach(int x in new[]{7,25,37,55})Put(1,0x3d,x,8);
            foreach(int x in new[]{23,39})Put(2,0x20,x,23);
            Put(2,0x29,13+seed%3*2,8);Put(2,0x29,47-seed%3*2,8);
        }
        else
        {
            // A carpeted court flanked by two galleries. The cross aisles
            // stay open through all three levels and end at the central stairs.
            int inset=motif%3;
            string cloth=floor switch{1=>"Jade runner",2=>"Indigo runner",_=>"Rose runner"};
            for(int y=11;y<=41;y+=10)
                foreach(var prop in HomeKits[cloth].Parts)a.Add(prop.At(29,y));
            foreach(int x in new[]{8,20+inset,42-inset,54})
                foreach(int y in new[]{10,24,37,49})Put(1,0x39,x,y);
            foreach(int x in new[]{25,37})foreach(int y in new[]{13,26,38,49})Put(2,0x20,x,y);
            foreach(int x in new[]{14,48})
            {
                int y=12+seed%3;
                Put(2,0x1d,x,y);Put(2,0x1d,x,47-seed%3);
                foreach(int j in new[]{21,36})
                {
                    foreach(var prop in HomeKits[floor==1?"Rose rug":"Indigo rug"].Parts)a.Add(prop.At(x-2,j));
                    if(floor!=1)Put(2,0x24,x-1,j);
                    else foreach(int i in new[]{x-2,x+2})Put(2,0x20,i,j+2);
                }
            }
        }
        return s;
    }
}
