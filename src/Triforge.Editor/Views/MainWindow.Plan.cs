using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly FloorPlan _plan=new();
    private Panel _planLayer;
    private readonly WrapPanel _floorBar=new(){ItemSpacing=6,LineSpacing=4};
    private readonly TextBlock _planHover=new(){FontSize=12.5,Foreground=Brushes.White};
    private readonly ComboBox _dungeonChoice=new(){Name="DungeonChoice",MinWidth=185,MaxWidth=260,MaxDropDownHeight=390};
    private readonly StackPanel _portalsPanel=new(){Spacing=7,Margin=new Thickness(10)};
    private readonly WrapPanel _atlasFloors=new(){ItemSpacing=12,LineSpacing=12,Margin=new Thickness(14)};
    private readonly ScrollViewer _atlas=new(){HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    internal readonly ToggleButton DungeonTab=new(){Name="DungeonOverviewTab",Content="Dungeon Overview"};
    private readonly List<FloorPlan> _atlasPlans=new();
    private Button _planButton;
    private int _planDungeon=-1,_planFloor,_planRevision;
    private bool _planAll,_choosingDungeon;
    private bool PlanOn=>_planLayer?.IsVisible==true;
    internal Task DungeonOverviewAction=Task.CompletedTask;
    internal Task DungeonOverviewDraw=Task.CompletedTask;
    private sealed record DungeonChoice(int Id,string Name){public override string ToString()=>Name;}
    internal sealed record DungeonGate(int Room,MapNode Outside,PixelPoint OutsideAt,PixelPoint InsideAt,PixelPoint ReturnAt,string Name,bool Enter,bool Leave);

    private void AddPlanLayer(Panel mapArea)
    {
        WirePlan(_plan,true);
        _plan.TopPadding=8;
        _atlas.Content=_atlasFloors;_atlas.IsVisible=false;
        _atlas.SizeChanged+=(_,_)=>FitAtlasCards();
        _planLayer=new Panel{IsVisible=false,Background=Ui.Bg};
        var canvas=new Panel{Children={_plan,_atlas,_newRoomPanel}};
        var overview=new DockPanel();
        var top=new Border{Background=Ui.Head,Padding=new Thickness(10,8),Child=_floorBar};
        overview.Children.Add(Docked(top,Dock.Top));
        var bottom=new Border{Padding=new Thickness(10,5),Background=Ui.Head,Child=_planHover};
        overview.Children.Add(Docked(bottom,Dock.Bottom));
        var side=new Border{Width=270,Background=Ui.Island,Child=new ScrollViewer{Content=_portalsPanel}};
        overview.Children.Add(Docked(side,Dock.Right));overview.Children.Add(canvas);
        _planLayer.Children.Add(overview);
        _dungeonChoice.SelectionChanged+=(_,_)=>{
            if(!_choosingDungeon && _dungeonChoice.SelectedItem is DungeonChoice chosen)
                ShowFloor(chosen.Id,FirstFloor(chosen.Id));
        };
        AddHandler(KeyDownEvent,(_,e)=>{
            if(e.Key!=Key.Tab || e.KeyModifiers.AsCtrl()!=KeyModifiers.None || Typing(e.Source))return;
            if(!PlanOn && _open?.Kind!=MapKind.Room)return;
            if(!PlanOn && !MapCatalog.FloorOf.ContainsKey(_open.Id))
            {
                _state.Text="This room is on no dungeon's floor (a house, a cave). The Dungeon Overview tab shows the dungeons.";e.Handled=true;return;
            }
            TogglePlan();e.Handled=true;
        },RoutingStrategies.Tunnel);
        Closed+=(_,_)=>ReleaseAtlas();
    }

    private void WirePlan(FloorPlan plan,bool editable)
    {
        plan.RoomClicked+=id=>DungeonOverviewAction=OpenOverviewRoom(id);
        plan.FloorClicked+=f=>ShowFloor(_planDungeon,f);
        plan.ExteriorClicked+=id=>DungeonOverviewAction=OpenExteriorOf(id);
        if(editable)plan.EmptyClicked+=(x,y)=>AskNewRoom(x,y);
        plan.HoverText+=t=>_planHover.Text=t??"Click a room to edit it. Select a floor or All floors to browse.";
    }
    private async Task OpenOverviewRoom(int id)
    {
        if(Find(Maps,MapKind.Room,id) is not {} node)return;
        if(_open==node){ClosePlan();return;}
        await VisitInterior(_open,new InteriorLink(node,null,null,"Dungeon overview"));
    }
    private async Task OpenExteriorOf(int id)
    {
        var gates=DungeonGates().Where(g=>g.Room==id).ToArray();
        if(gates.Length==0)return;
        await TravelGate(gates[0],false);
    }
    private Button PlanButton()
    {
        _planButton=Ui.IconButton(Ui.Grid,"Dungeon Overview","See all the dungeon's rooms and floors, and visit its exterior (Tab)",TogglePlan,"flat");
        return _planButton;
    }
    private void TogglePlan()
    {
        if(PlanOn){ClosePlan();return;}
        DungeonOverviewAction=EnterDungeonOverview();
    }
    private async Task EnterDungeonOverview(int? pickDungeon=null,int? pickFloor=null)
    {
        if(_open==null || _openPicture==null || _painting || _picking || _clipboardApplying || _committingPaint || _preparingPaint)
        {DungeonTab.IsChecked=PlanOn;return;}
        if(Shapes!=null || GeneratorsOpen)
        {
            await ChangeWorkspace(0);
            if(Shapes!=null || GeneratorsOpen){DungeonTab.IsChecked=PlanOn;return;}
        }
        var start=_open;
        var linked=DungeonGates().Where(g=>g.Outside.Kind==start.Kind && g.Outside.Id==start.Id).ToArray();
        int dungeon=-1,floor=0;
        if(start.Kind==MapKind.Room && MapCatalog.FloorOf.TryGetValue(start.Id,out var at)){dungeon=at.Dungeon;floor=at.Floor;}
        else if(linked.FirstOrDefault() is {} gate && MapCatalog.FloorOf.TryGetValue(gate.Room,out var inside)){dungeon=inside.Dungeon;floor=inside.Floor;}
        else
        {
            dungeon=Dungeons().Any(d=>d.Id==_planDungeon)?_planDungeon:Dungeons().FirstOrDefault()?.Id??-1;
            if(dungeon>=0)floor=FirstFloor(dungeon);
        }
        if(pickDungeon is int selected){dungeon=selected;floor=pickFloor??FirstFloor(selected);}
        if(dungeon<0){DungeonTab.IsChecked=false;_state.Text="No dungeon to show yet. Generate a dungeon or create rooms first.";return;}
        ShowEditor();
        ShowFloor(dungeon,floor);
    }
    private void ActivatePlan()
    {
        _planLayer.IsVisible=true;
        if(_pages!=null)_pages.Children[0].IsVisible=false;
        if(_mapTools!=null)_mapTools.IsVisible=false;
        DungeonTab.IsChecked=true;_editorTab.IsChecked=false;OverviewTab.IsChecked=false;
        _planHover.Text="Click a room to edit it. Stairs change floor; Exterior opens its linked map.";
    }
    private void ClosePlan()
    {
        if(!PlanOn)return;
        _planRevision++;_planLayer.IsVisible=false;_newRoomPanel.IsVisible=false;
        _plan.Show([],[],-1);ReleaseAtlas();
        if(_pages!=null)_pages.Children[0].IsVisible=true;
        if(_mapTools!=null)_mapTools.IsVisible=true;
        DungeonTab.IsChecked=false;_editorTab.IsChecked=true;
    }
    private static string FloorName(int floor)=>floor<0?$"B{-floor}":$"{floor+1}F";
    private DungeonChoice[] Dungeons()=>MapCatalog.FloorOf.Values.Select(v=>v.Dungeon).Concat(_places.Places
        .Where(p=>p.Kind is Triforge.Modding.PlaceKind.Dungeon or Triforge.Modding.PlaceKind.Cave).Select(KeyOf))
        .Distinct().Select(id=>new DungeonChoice(id,PlaceOfKey(id)?.Name??MapCatalog.DungeonName(id))).OrderBy(d=>d.Name).ToArray();
    private int[] Floors(int dungeon)=>MapCatalog.FloorOf.Values.Where(v=>v.Dungeon==dungeon).Select(v=>v.Floor)
        .Concat(PlaceOfKey(dungeon)?.Floors.Select(f=>f.Floor)??Enumerable.Empty<int>()).Distinct().OrderByDescending(f=>f).ToArray();
    private int FirstFloor(int dungeon)=>Floors(dungeon).OrderBy(f=>Math.Abs(f)).ThenByDescending(f=>f).FirstOrDefault();

    // The entrance index uses real native entrance records and authored
    // transfer commands, rather than guessing a room by its display name.
    internal List<DungeonGate> DungeonGates()
    {
        var gates=new List<DungeonGate>();
        bool IsDungeon(int room)=>MapCatalog.FloorOf.ContainsKey(room);
        if(_ow!=null && _tables!=null)
        {
            foreach(var d in _ow.Entrances.Concat(_ow.Holes))
            {
                if(d.Entrance<0 || d.Entrance>=_tables.Entrances.Count)continue;
                int room=_tables.Entrances.Get(EventTables.E+"rooms",d.Entrance);
                if(!IsDungeon(room) || Find(Maps,MapKind.Area,d.Area) is not {} map)continue;
                int x=(_tables.Entrances.Get(EventTables.E+"playerX",d.Entrance)&511);
                int y=(_tables.Entrances.Get(EventTables.E+"playerY",d.Entrance)&511);
                var at=new PixelPoint(d.X,d.Y);
                gates.Add(new(room,map,at,new((x+8)/16,(y+20)/16),at,Events.EntranceName(d.Entrance),true,_ow.Entrances.Contains(d)));
            }
        }
        if(_book==null || _bookBroken)return gates;
        var authored=new List<DungeonGate>();
        foreach(var ev in _book.Events)
        foreach(var c in ev.Pages.SelectMany(p=>p.Commands).Where(c=>c.Op=="transfer"))
        {
            int kind=c.Arg(0),id=c.Arg(1);
            if(StoryMap(ev.Map) is not {} source)continue;
            if(source.Kind is MapKind.Field or MapKind.Area)
            {
                int room=kind==2?id:kind==1 && _tables!=null && id>=0 && id<_tables.Entrances.Count?_tables.Entrances.Get(EventTables.E+"rooms",id):-1;
                if(!IsDungeon(room))continue;
                var inside=kind==2?new PixelPoint(c.Arg(2),c.Arg(3)):new PixelPoint((_tables.Entrances.Get(EventTables.E+"playerX",id)&511)/16,(_tables.Entrances.Get(EventTables.E+"playerY",id)&511)/16);
                var at=new PixelPoint(ev.X,ev.Y);
                if(authored.Any(g=>g.Room==room && g.Outside==source && Math.Abs(g.OutsideAt.X-at.X)+Math.Abs(g.OutsideAt.Y-at.Y)<=1))continue;
                authored.Add(new(room,source,at,inside,at,ev.Name,true,false));
            }
            else if(source.Kind==MapKind.Room && IsDungeon(source.Id) && kind is 0 or 3 && Find(Maps,kind==0?MapKind.Area:MapKind.Field,id) is {} outside)
            {
                var at=new PixelPoint(c.Arg(2),c.Arg(3));
                var inside=new PixelPoint(ev.X,ev.Y);
                int existing=authored.FindIndex(g=>g.Room==source.Id && g.Outside==outside && !g.Leave && Math.Abs(g.OutsideAt.X-at.X)+Math.Abs(g.OutsideAt.Y-at.Y)<=5);
                if(existing>=0){authored[existing]=authored[existing] with{ReturnAt=at,Leave=true};continue;}
                if(!authored.Any(g=>g.Room==source.Id && g.Outside==outside && g.Leave && Math.Abs(g.ReturnAt.X-at.X)+Math.Abs(g.ReturnAt.Y-at.Y)<=1))
                    authored.Add(new(source.Id,outside,at,inside,at,ev.Name,false,true));
            }
        }
        // In case events were authored in reverse order, pair exact adjacent
        // exit/entrance records without inventing a link.
        foreach(var entry in authored.Where(g=>g.Enter&&!g.Leave).ToArray())
        {
            var exit=authored.FirstOrDefault(g=>!g.Enter&&g.Leave&&g.Room==entry.Room&&g.Outside==entry.Outside &&
                Math.Abs(g.ReturnAt.X-entry.OutsideAt.X)+Math.Abs(g.ReturnAt.Y-entry.OutsideAt.Y)<=5);
            if(exit==null)continue;
            int i=authored.IndexOf(entry);authored[i]=entry with{Leave=true,ReturnAt=exit.ReturnAt};authored.Remove(exit);
        }
        gates.AddRange(authored);return gates;
    }
    internal async Task TravelGate(DungeonGate gate,bool enter)
    {
        var room=Find(Maps,MapKind.Room,gate.Room);if(room==null)return;
        var target=enter?room:gate.Outside;
        var at=enter?gate.InsideAt:gate.ReturnAt;
        if(_open?.Kind==target.Kind&&_open.Id==target.Id){ClosePlan();return;}
        await VisitInterior(enter?gate.Outside:room,new InteriorLink(target,at,null,gate.Name));
    }
    private void GateRail(int dungeon)
    {
        _portalsPanel.Children.Clear();
        var rooms=MapCatalog.FloorOf.Count(p=>p.Value.Dungeon==dungeon);
        _portalsPanel.Children.Add(new TextBlock{Text=$"{rooms} {(rooms == 1 ? "room" : "rooms")} · {Floors(dungeon).Length} {(Floors(dungeon).Length == 1 ? "floor" : "floors")}",FontWeight=FontWeight.SemiBold,FontSize=16});
        _portalsPanel.Children.Add(new TextBlock{Text="Exterior links",Foreground=Ui.Gold,FontWeight=FontWeight.SemiBold});
        var gates=DungeonGates().Where(g=>MapCatalog.FloorOf.TryGetValue(g.Room,out var f)&&f.Dungeon==dungeon).ToArray();
        if(gates.Length==0)_portalsPanel.Children.Add(new TextBlock{Text="No door from outside leads in here yet.",TextWrapping=TextWrapping.Wrap,Foreground=Ui.Muted});
        foreach(var gate in gates)
        {
            string name=Find(Maps,MapKind.Room,gate.Room)?.Name??"Entrance";
            var card=new StackPanel{Spacing=4};
            card.Children.Add(new TextBlock{Text=gate.Outside.Name,FontWeight=FontWeight.SemiBold,TextWrapping=TextWrapping.Wrap});
            card.Children.Add(new TextBlock{Text=$"{name} · {FloorName(MapCatalog.FloorOf[gate.Room].Floor)}",FontSize=12,Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap});
            card.Children.Add(new TextBlock{Text=$"Entrance {gate.OutsideAt.X}, {gate.OutsideAt.Y}"+(gate.Leave?$" · return {gate.ReturnAt.X}, {gate.ReturnAt.Y}":""),FontSize=11,Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap});
            var row=new WrapPanel{ItemSpacing=4};
            var go=new Button{Name="DungeonEnter",Content="Enter room",IsEnabled=gate.Enter||gate.Leave};
            var back=new Button{Name="DungeonExterior",Content=gate.Leave?"Go outside":"View exterior"};
            go.Click+=(_,_)=>DungeonOverviewAction=TravelGate(gate,true);
            back.Click+=(_,_)=>DungeonOverviewAction=TravelGate(gate,false);
            row.Children.Add(go);row.Children.Add(back);card.Children.Add(row);
            _portalsPanel.Children.Add(new Border{Background=Ui.Bg,Padding=new Thickness(8),CornerRadius=new CornerRadius(6),Child=card});
        }
        _portalsPanel.Children.Add(new TextBlock{Text="Navigation only. No game events run and no project data changes. Alt+Left returns to the previous map.",TextWrapping=TextWrapping.Wrap,Foreground=Ui.Muted,FontSize=12});
    }
    private List<FloorPlan.Room> BuildPlanRooms(int dungeon,int floor,HashSet<int> exits,bool mini=false)
    {
        var ids=MapCatalog.FloorOf.Where(p=>p.Value==(dungeon,floor)).Select(p=>p.Key).Order().ToArray();
        var onPlan=ids.ToHashSet();var rooms=new List<FloorPlan.Room>();
        foreach(int id in ids)
        {
            var node=Find(Maps,MapKind.Room,id);
            var r=new FloorPlan.Room{Id=id,X=id&15,Y=GridY(id),Name=node?.Name??MapCatalog.Title(id),Exterior=exits.Contains(id)};
            foreach(var (way,to) in WaysOut(id))
                if(MapCatalog.FloorOf.TryGetValue(to,out var t) && t.Dungeon==dungeon && t.Floor!=floor && !r.Ways.Any(w=>w.ToFloor==t.Floor))
                    r.Ways.Add(((t.Floor>floor?"↑ ":"↓ ")+FloorName(t.Floor),t.Floor>floor,t.Floor));
            if(_ro.Has(id))foreach(var d in _ro.Get(id).Doors.SelectMany(l=>l))
            {
                int side=(int)d.Side&3,pos=Math.Min(d.Position,11);
                if(IsExitType(d.Type)||!onPlan.Contains(LeadsTo(id,side,pos).Room))continue;
                var (x,y,w,h)=RoomLook.DoorFrame(side,pos);
                int along=side<2?x+w/2:y+h/2;
                if(!r.Doors.Contains((side,along)))r.Doors.Add((side,along));
            }
            if(_drawn.TryGetValue((MapKind.Room,id),out var mp)&&mp?.Picture!=null)r.Picture=PlanPicture(mp.Picture,mini);
            rooms.Add(r);
        }
        return rooms;
    }
    private static Avalonia.Media.Imaging.Bitmap PlanPicture(Picture src,bool mini)
    {
        if(!mini)return Bitmaps.From(src);
        const int size=128;var p=new Picture(size,size);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            Array.Copy(src.Bgra,((y*src.Height/size)*src.Width+x*src.Width/size)*4,p.Bgra,(y*size+x)*4,4);
        return Bitmaps.From(p);
    }
    private void ShowFloor(int dungeon,int floor)
    {
        _planDungeon=dungeon;_planFloor=floor;_planAll=false;
        int revision=++_planRevision;ReleaseAtlas();
        _atlas.IsVisible=false;_plan.IsVisible=true;
        ActivatePlan();
        var exits=DungeonGates().Select(g=>g.Room).ToHashSet();
        var rooms=BuildPlanRooms(dungeon,floor,exits);
        _plan.Show(rooms,EmptyPlaces(dungeon,floor,rooms),_open?.Kind==MapKind.Room?_open.Id:-1);
        FloorBar(dungeon,floor);GateRail(dungeon);
        DungeonOverviewDraw=DrawPlanRooms(_plan,revision,false);
    }
    internal void ShowAllDungeonFloors()
    {
        if(_planDungeon<0)return;
        int dungeon=_planDungeon;int revision=++_planRevision;_planAll=true;
        _plan.IsVisible=false;_plan.Show([],[],-1);_atlas.IsVisible=true;ReleaseAtlas();ActivatePlan();
        var exits=DungeonGates().Select(g=>g.Room).ToHashSet();
        foreach(int floor in Floors(dungeon))
        {
            var plan=new FloorPlan{Width=320,Height=280,TopPadding=8};
            WirePlan(plan,false);var rooms=BuildPlanRooms(dungeon,floor,exits,true);
            plan.Show(rooms,[],_open?.Kind==MapKind.Room?_open.Id:-1);
            _atlasPlans.Add(plan);
            var header=new Button{Content=$"{FloorName(floor)} · {rooms.Count} rooms  →",HorizontalAlignment=HorizontalAlignment.Stretch};
            header.Click+=(_,_)=>ShowFloor(dungeon,floor);
            var panel=new StackPanel{Spacing=4,Children={header,plan}};
            _atlasFloors.Children.Add(new Border{Background=Ui.Island,Padding=new Thickness(5),CornerRadius=new CornerRadius(6),Child=panel});
        }
        FitAtlasCards();FloorBar(dungeon,_planFloor);GateRail(dungeon);
        DungeonOverviewDraw=DrawAtlas(revision);
    }
    private void FitAtlasCards()
    {
        if(!_planAll||_atlasPlans.Count==0||_atlas.Bounds.Width<=0)return;
        double width=Math.Max(260,_atlas.Bounds.Width-48);
        int cols=Math.Clamp((int)(width/305),1,Math.Min(4,_atlasPlans.Count));
        double cell=Math.Clamp((width-(cols-1)*12)/cols-10,245,465);
        int rows=(_atlasPlans.Count+cols-1)/cols;
        double h=Math.Clamp((_atlas.Bounds.Height-30-rows*55)/Math.Max(1,rows),225,340);
        foreach(var plan in _atlasPlans){plan.Width=cell;plan.Height=h;}
    }
    private async Task DrawAtlas(int revision)
    {
        foreach(var plan in _atlasPlans.ToArray())
        {
            if(!PlanOn||revision!=_planRevision)return;
            await DrawPlanRooms(plan,revision,true);
        }
    }
    private async Task DrawPlanRooms(FloorPlan plan,int revision,bool mini)
    {
        foreach(int id in plan.Rooms.Where(r=>r.Picture==null).Select(r=>r.Id).ToArray())
        {
            if(!PlanOn||revision!=_planRevision)return;
            MapPicture mp;
            try{mp=await GameEngine.Room(id,_props.Header(id),_ro.Has(id)?_ro.Get(id):null);}
            catch{continue;}
            if(!PlanOn||revision!=_planRevision)return;
            if(mp?.Picture==null)continue;
            if(!mini)_drawn[(MapKind.Room,id)]=mp;
            plan.SetPicture(id,PlanPicture(mp.Picture,mini));
        }
    }
    private void ReleaseAtlas()
    {
        foreach(var p in _atlasPlans)p.Show([],[],-1);
        _atlasPlans.Clear();_atlasFloors.Children.Clear();
    }
    private void FloorBar(int dungeon,int floor)
    {
        _floorBar.Children.Clear();
        _choosingDungeon=true;var choices=Dungeons();_dungeonChoice.ItemsSource=choices;
        _dungeonChoice.SelectedItem=choices.FirstOrDefault(d=>d.Id==dungeon);_choosingDungeon=false;
        _floorBar.Children.Add(_dungeonChoice);
        var all=new ToggleButton{Name="DungeonAllFloors",Content="All floors",IsChecked=_planAll};
        all.Click+=(_,_)=>ShowAllDungeonFloors();_floorBar.Children.Add(all);
        foreach(int f in Floors(dungeon))
        {
            var b=new ToggleButton{Content=FloorName(f),IsChecked=!_planAll&&f==floor,MinWidth=44,HorizontalContentAlignment=HorizontalAlignment.Center};
            b.Click+=(_,_)=>ShowFloor(dungeon,f);_floorBar.Children.Add(b);
        }
        if(!_planAll && PlaceOfKey(dungeon) is {} p)
        {
            AddFloorButtons(p);
            var rename=PlaceNameButton(p);_floorBar.Children.Add(rename);
            var del=new Button{Content="Delete dungeon"};
            del.Click+=async(_,_)=>{if(await Dialogs.Ask(this,$"Delete {p.Name}?","All its floors and rooms are taken away (Ctrl+Z brings them back).","Delete","Cancel")==0)DeletePlace(p.Id);};
            _floorBar.Children.Add(del);
        }
        var close=new Button{Content="Back to map (Tab)"};
        close.Click+=(_,_)=>ClosePlan();_floorBar.Children.Add(close);
    }
    internal FloorPlan PlanControl=>_plan;
    internal bool PlanShown=>PlanOn;
    internal void TestTogglePlan()=>TogglePlan();
    internal int PlanFloor=>_planFloor;
    internal int AtlasFloorCount=>_atlasPlans.Count;
    internal int AtlasRoomCount=>_atlasPlans.Sum(p=>p.Rooms.Count);
}
