using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void DungeonConnectionTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        if(Environment.GetCommandLineArgs().Contains("--facades"))FacadeRules(log);
        void Check(bool good,string what){log((good?"PASS ":"FAIL ")+what);if(!good)throw new Exception(what);}
        void Wait()=>Pump(Task.Delay(110));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        string P(string s)=>Path.Combine(folder,s+".png");
        bool native=Environment.GetCommandLineArgs().Contains("--brushes");
        bool portal=native || Environment.GetCommandLineArgs().Contains("--portal");
        if(native)
        {
            var node=Find(w.Maps,MapKind.Area,0x2c);
            w.Select(node);Pump(w.Open(node));Wait();
        }
        var ground=native?null:w.FieldTilesNow(1).Cast<int>().ToArray();
        var source=w.TestRoomsJson;var events=w.BookModel.ToJson();
        w.StartDungeonSketch();var d=w.DungeonTool;
        void Ready(){Pump(d.Pending);Wait();}
        Ready();d.PlaceName.Text="Moonstone Keep";
        Check(d.Site!=null && d.Site.Field!=native,"Target the open overworld map");
        log($"Dungeon initial entrance {d.Site.Script} at {d.Door}, {d.Site.Spots.Count} valid spots");
        Click(d.MoveEntrance);Wait();
        var g=d.Picker;Pump(g.Pending);Wait();
        if(portal){g.Kind.SelectedIndex=1;Pump(g.Pending);Wait();}
        Check(g.Use.IsEnabled && g.Site.Arch!=portal,"Suggest a reachable entrance");
        // The test start reserves x=14..16, y=14..16. Beside it only a
        // compact arch fits. North of it there is space for a full keep.
        bool full=!native && Environment.GetCommandLineArgs().Contains("--facades") &&
            !Environment.GetCommandLineArgs().Contains("--tight");
        var pick=g.Site.Spots.Where(p=>p!=g.Door).OrderBy(p=>Math.Abs(p.X-18)+Math.Abs(p.Y-(full?12:15))).First();
        g.CanvasMap.TestPress(new(0,0),false);g.CanvasMap.TestRelease(new(0,0));Wait();
        Check(!g.Use.IsEnabled && !g.Door.HasValue,"Refuse a blocked or out-of-bounds landing");
        g.CanvasMap.TestPress(pick,false);g.CanvasMap.TestRelease(pick);Wait();
        Check(g.Use.IsEnabled && g.Door==pick,"Reposition entrance on the map");
        Snap(g,P("site"));Click(g.Use);Wait();Ready();
        Check(d.Linked && d.Door==pick && d.Site.Arch!=portal,"Use chosen spot");
        log($"Dungeon chosen {d.Site.Script} at {pick.X},{pick.Y}, return {pick.X},{pick.Y+d.Site.ReturnGap}");
        Check(d.Routes().Where(r=>r.Name=="Leave").Count(r=>r.TY==pick.Y+(portal?3:2))==2,"Return outside the trigger radius on both halves");
        d.FloorCount.Value=6;d.Direction.SelectedIndex=1;Ready();
        Check(d.Levels.Count==6 && d.Levels[5].Number==-5 && d.Levels.Sum(l=>l.Ways.Count)==10,"Six levels down to B5");
        d.SwitchFloor(3);Ready();var keep=d.Plan.Rooms.ToHashSet();
        Click(d.ClearButton);Ready();d.SwitchFloor(0);Ready();
        Check(!d.ApplyButton.IsEnabled && d.Notice.Contains("B3"),"Block an unfinished floor even on another tab");
        Click(d.UndoButton);Ready();
        Check(d.ApplyButton.IsEnabled && keep.SetEquals(d.Plan.Rooms),"Undo returns to the edited tab");
        d.FloorCount.Value=1;d.FloorCount.Value=6;d.SwitchFloor(3);Ready();
        Check(keep.SetEquals(d.Plan.Rooms),"Restore drawings on re-enabled levels");
        d.Direction.SelectedIndex=portal?1:0;
        d.FloorCount.Value=3;d.Sliders["Rooms"].Value=7;Ready();
        Check(d.Levels.Count==3 && d.Levels.Sum(l=>l.Ways.Count)==4,"Two matched stair pairs on three floors");
        d.SwitchFloor(1);Ready();
        var target=d.Levels[1].Ways.Keys.Last();
        d.Inspect(target);Ready();Click(d._go);Ready();
        Check(d.Plan==d.Levels[2].Draft && d.Board.Selected==d.Plan.Start,"Follow stairs to the matching room");
        Click(d._go);Ready();
        Check(d.Plan==d.Levels[1].Draft && d.Board.Selected==target,"Follow back to the right floor and room");
        d.Inspect(target);Ready();Click(d.FitButton);Wait();Snap(d,P("tower"));
        int chosen=d.Appearance.SelectedIndex;
        if(!portal)for(int i=0;i<w.TestLooks(0).Count;i++)
        {
            d.Appearance.SelectedIndex=i;
            foreach(var level in d.Levels.Take(2))
            foreach(var cell in level.Ways.Keys.Append(level.Draft.Start).Distinct())
            {
                var room=level.Rooms[cell];int id=level.Id(cell);
                var picture=GameEngine.Room(id,room.Header,room.Shape);Pump(picture);
                var points=d.Routes().Where(r=>r.Map==EventBook.MapKey(true,id)).Select(r=>(r.X,r.Y))
                    .Concat(d.Routes().Where(r=>r.Type==2 && r.To==id).Select(r=>(r.TX,r.TY)));
                var error=level.Draft.CheckPaths(cell,room,picture.Result.Attributes,false,points);
                if(error!=null)throw new Exception(w.TestLooks(0)[i].Name+" "+error);
            }
        }
        if(!portal)Check(true,"Reachable landings in all "+w.TestLooks(0).Count+" dungeon graphics sets");
        d.Appearance.SelectedIndex=chosen;Ready();
        Click(d.ApplyButton);Ready();Check(d.Accepted,"Game accepted stairs. "+d.Notice);
        Pump(w.DungeonFinished);Wait();
        var saved=w.TestRoomsJson;var after=w.BookModel.ToJson();
        var book=RoomBook.FromJson(saved);
        foreach(var l in d.Levels)
        {
            log($"Dungeon {l.Number} {l.Bank:X} rooms "+string.Join(" ",l.Rooms.Keys.Select(p=>l.Id(p).ToString("X"))));
            foreach(var (cell,to) in l.Ways)
            {
                int id=l.Id(cell);
                Check(w.TestWayOf(id,1)==to && w.TestWayOf(to,1)==id,$"Stairs {id:X} -> {to:X} and back");
                var links=w.BookModel.Events.Where(e=>e.Map==EventBook.MapKey(true,id)).ToList();
                Check(links.Count==2 && links.All(e=>e.Pages[0].Commands.Single().Arg(1)==to),"Both halves match "+id.ToString("X"));
            }
        }
        Check(book.Rooms.Count==21,"All 21 rooms saved in one dungeon");
        if(Environment.GetCommandLineArgs().Contains("--dungeon-overview"))
        {
            var gateRoom=d.Levels[0].Id(d.Levels[0].Draft.Start);
            Check(w.PlanShown,"Generated dungeon opens its dedicated overview");
            Pump(w.DungeonOverviewDraw);Wait();Snap(w,P("floor-overview"));
            var roofs=w.DungeonGates().Where(g=>g.Room==gateRoom).ToArray();
            Check(roofs.Length==1&&roofs[0].Enter&&roofs[0].Leave,"Paired doorway links appear once, with return location");
            var gate=roofs.Single();var entryNode=w.OpenNode;
            Click(w.GetVisualDescendants().OfType<ToggleButton>().First(b=>b.Name=="DungeonAllFloors"));Pump(w.DungeonOverviewDraw);Wait();
            Check(w.AtlasFloorCount==3&&w.AtlasRoomCount==21,"All 21 rooms visible across three floors simultaneously");
            Snap(w,P("all-floors"));
            Click(w.GetVisualDescendants().OfType<Button>().First(b=>b.Name=="DungeonExterior"));Pump(w.DungeonOverviewAction);Wait();
            log($"Outside {w.OpenNode.Kind}/{w.OpenNode.Id} expected {d.Site.Map.Kind}/{d.Site.Map.Id}; arrival {w.MapGrid.ArrivalCell} expected {gate.ReturnAt}");
            Check(w.OpenNode.Kind==d.Site.Map.Kind&&w.OpenNode.Id==d.Site.Map.Id&&w.MapGrid.ArrivalCell==gate.ReturnAt,"Exterior navigation lands on exact authored return tile");
            Click(w.DungeonTab);Pump(w.DungeonOverviewAction);Pump(w.DungeonOverviewDraw);Wait();
            Check(w.PlanShown&&w.PlanControl.Rooms.Any(r=>r.Id==gateRoom&&r.Exterior),"Exterior opens the linked dungeon with entrance marker");
            Click(w.GetVisualDescendants().OfType<Button>().First(b=>b.Name=="DungeonEnter"));Pump(w.DungeonOverviewAction);Wait();
            Check(w.OpenNode.Kind==entryNode.Kind&&w.OpenNode.Id==entryNode.Id&&w.MapGrid.ArrivalCell==gate.InsideAt,"Enter navigation reaches exact dungeon arrival");
            Pump(w.TravelBack());Wait();Check(w.OpenNode.Kind==d.Site.Map.Kind&&w.OpenNode.Id==d.Site.Map.Id,"Back restores exterior navigation");
            Check(w.BookModel.ToJson()==after&&w.TestRoomsJson==saved,"Overview navigation does not edit project data");
            var nativeLink=w.DungeonGates().FirstOrDefault(g=>g.Outside.Kind==MapKind.Area&&g.Room<MapCatalog.RoomCount);
            if(nativeLink!=null)
            {
                Pump(w.TravelGate(nativeLink,true));Wait();
                Check(w.OpenNode.Kind==MapKind.Room&&w.OpenNode.Id==nativeLink.Room,"Native dungeon entrance also navigates correctly");
                Click(w.DungeonTab);Pump(w.DungeonOverviewAction);Pump(w.DungeonOverviewDraw);Wait();
                Check(w.PlanShown&&w.PlanControl.Rooms.Any(r=>r.Id==nativeLink.Room),"Native dungeon appears in overview");
                Pump(w.TravelGate(nativeLink,false));Wait();
                Check(w.OpenNode.Kind==nativeLink.Outside.Kind&&w.OpenNode.Id==nativeLink.Outside.Id&&w.MapGrid.ArrivalCell==nativeLink.ReturnAt,"Native exterior lands at the actual overworld entrance");
            }
            return;
        }
        var all=book.Rooms.Select(r=>r.Id).ToHashSet();
        var edges=all.ToDictionary(id=>id,_=>new HashSet<int>());
        foreach(var level in d.Levels)
        foreach(var p in level.Rooms.Keys)
        {
            int id=level.Id(p);
            foreach(int side in level.Draft.Sides(p))edges[id].Add(level.Id(DungeonDraft.Next(p,side)));
            if(w.TestWayOf(id,1) is int t and >=0)edges[id].Add(t);
        }
        var seen=new HashSet<int>();var visit=new Queue<int>();
        var entry=w.BookModel.Events.First(e=>e.Map==d.Site.Script && e.X==pick.X && e.Y==pick.Y);
        visit.Enqueue(entry.Pages[0].Commands[0].Arg(1));
        while(visit.TryDequeue(out int id))if(seen.Add(id))foreach(int n in edges[id])visit.Enqueue(n);
        Check(all.SetEquals(seen) && edges.All(k=>k.Value.All(n=>edges[n].Contains(k.Key))),"Every room reachable from the gate and every connection reversible");
        var flight=d.Levels[0].Ways.Single();int stairs=d.Levels[0].Id(flight.Key);
        Pump(w.TestSetWay(stairs,1,d.Levels[2].Id(d.Levels[2].Draft.Start)));Wait();
        Check(w.BookModel.Events.Count(e=>e.Map==EventBook.MapKey(true,stairs) && e.Pages[0].Commands[0].Arg(1)==w.TestWayOf(stairs,1))==2,
            "Changing stair destination updates both touch events");
        Pump(w.UndoStep(true));Wait();
        Check(w.TestWayOf(stairs,1)==flight.Value && w.BookModel.ToJson()==after,"Undo stair redirection including its landing events");
        int[] final=native?null:w.FieldTilesNow(1).Cast<int>().ToArray();
        Check(native || FacadeChanges(d,ground,w.FieldTilesNow(1)) && (portal?d.Facades.Count==0:d.Facades.Count==1),"Touch only the entrance footprint");
        Check(!w.GateSite(d.Site.Map,d.Site.Arch).Spots.Contains(pick),"Protect the new event and gate");
        Pump(w.UndoStep(true));Wait();Check(w.TestRoomsJson==source && w.BookModel.ToJson()==events,"Undo removes every level and event");
        Check(native || w.FieldTilesNow(1).Cast<int>().SequenceEqual(ground),"Undo restores the exact ground");
        Pump(w.UndoStep(false));Wait();Check(w.TestRoomsJson==saved && w.BookModel.ToJson()==after,"Redo restores all floors");
        Check(w.Save(),"Save dungeon");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Wait();
        Check(reload.TestRoomsJson==saved && reload.BookModel.ToJson()==after,"Reopen with same rooms and transfers");
        Check(native || reload.FieldTilesNow(1).Cast<int>().SequenceEqual(final),"Entrance tiles persist after reload");
        if(!native){var field=Find(reload.Maps,MapKind.Field,1);reload.Select(field);Pump(reload.Open(field));Wait();Snap(reload,P("field"));}
        if(!native && portal && Environment.GetCommandLineArgs().Contains("--facades"))
        {
            // Exercise the actual Map menu command on a previously saved portal.
            var original=reload.BookModel.ToJson();
            void Upgrade(bool accept)
            {
                var task=reload.UpgradeFacades();
                Window dialog=null;
                for(int i=0;i<180 && !task.IsCompleted;i++)
                {
                    Wait();
                    dialog=reload.OwnedWindows.OfType<Window>().FirstOrDefault(v=>v.IsVisible);
                    if(dialog!=null)break;
                }
                var button=dialog?.GetVisualDescendants().OfType<Button>()
                    .FirstOrDefault(b=>b.Content?.ToString()==(accept?"Build them":"Cancel"));
                Check(button!=null,"Preview a saved portal as a dungeon building");
                if(accept)Snap(dialog,P("upgrade-preview"));
                Click(button);Pump(task);Wait();
            }
            Upgrade(false);
            Check(reload.BookModel.ToJson()==original && reload.FieldTilesNow(1).Cast<int>().SequenceEqual(final),
                "Cancel preserves the old portal and terrain");
            Upgrade(true);
            var upgraded=reload.FieldTilesNow(1).Cast<int>().ToArray();
            var upgradedBook=reload.BookModel.ToJson();
            var changed=upgraded.Where((v,i)=>v!=final[i]).Count();
            Check(full?changed>48:changed==14,full?"Upgrade uses a full keep on open ground":
                "Upgrade shrinks to an arch beside the protected start");
            Check(Enumerable.Range(14,3).All(y=>Enumerable.Range(14,3).All(x=>upgraded[y*30+x]==final[y*30+x])),
                "The starting area remains unchanged");
            var lanes=reload.BookModel.Events.Where(e=>e.Map==EventBook.FieldKey(1) && e.Y==pick.Y &&
                (e.X==pick.X || e.X==pick.X+1)).OrderBy(e=>e.X).ToList();
            Check(lanes.Count==2 && lanes.All(e=>e.Pages[^1].Sprite==-1) &&
                MainWindow.GeneratedDoor(lanes[0],0,out int a) && MainWindow.GeneratedDoor(lanes[1],1,out int b) && a==b,
                "Both portal lanes enter the same dungeon without swirl sprites");
            Pump(reload.UndoStep(true));Wait();
            Check(reload.BookModel.ToJson()==original && reload.FieldTilesNow(1).Cast<int>().SequenceEqual(final),
                "Undo restores the portal and ground together");
            Pump(reload.UndoStep(false));Wait();
            Check(reload.BookModel.ToJson()==upgradedBook && reload.FieldTilesNow(1).Cast<int>().SequenceEqual(upgraded),
                "Redo restores the building and paired events");
            Check(reload.Save(),"Save upgraded entrance");
            var reopened=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
            reopened.Show();Pump(reopened.Ready);Wait();
            Check(reopened.TestRoomsJson==saved && reopened.BookModel.ToJson()==upgradedBook &&
                reopened.FieldTilesNow(1).Cast<int>().SequenceEqual(upgraded),"Upgraded exterior and original rooms survive reopen");
            reopened.Close();
        }
        reload.Close();
    }
}
