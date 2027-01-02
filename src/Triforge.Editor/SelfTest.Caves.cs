using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.Api;
namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void CaveTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        if(Environment.GetCommandLineArgs().Contains("--cavefronts"))CaveFrontRules(log);
        void Check(bool good, string label) { log((good ? "PASS " : "FAIL ")+label); if(!good) throw new Exception(label); }
        void Wait(){ for(int i=0;i<400 && (i<7 || w.RoomBusy);i++) Pump(Task.Delay(16)); }
        void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        string FileFor(string name) => Path.Combine(folder, name + ".png");
        var old=w.TestRoomsJson;
        Pump(w.TestNewPlaceWindow(2)); Wait();
        Click(w.NewPlaceWindowShown.GetVisualDescendants().OfType<Button>().First(b=>b.Content as string=="Generate cave…"));
        var d=w.DungeonTool;
        void Ready(){Pump(d.Pending);Wait();}
        Ready();
        Check(d.Cave && d.IsVisible && d.Plan.Rooms.Count==8, "Generate cave from New place");
        d.Close(); Pump(w.DungeonFinished);
        Check(w.TestRoomsJson==old, "Cancel leaves rooms alone");
        w.StartCaveSketch(); d=w.DungeonTool; Ready();
        d.PlaceName.Text="Glowcap Hollow";
        d.Air.SelectedIndex=0;   // (the spores: none by default)
        d.Sliders["Rooms"].Value=11;
        d.Sliders["Loops"].Value=80;
        d.Sliders["Enemies"].Value=45;
        d.Sliders["Treasure"].Value=30;
        int chosen=d.Appearance.SelectedIndex;
        Check(d.ApplyButton.IsEnabled && d.Plan.Distances().Count==11 && !d.Plan.Sides(d.Plan.Start).Contains(1),"Connected floor with reserved cave mouth");
        var source=d.Plan.Doors.ToHashSet();
        Click(d.RefineButton);Ready();
        Check(source.SetEquals(d.Plan.Doors),"Refine keeps routes");
        var looks=w.TestLooks(2);
        void Verify(int cell,string label,bool save=false)
        {
            var room=d.Chambers[cell];
            var render=GameEngine.Room(d.Bank*256+cell,room.Header,room.Shape);Pump(render);
            var pic=render.Result;
            if(save){using var bmp=Controls.Bitmaps.From(pic.Picture);SavePng(bmp,FileFor(label));}
            var issue=d.Plan.CheckPaths(cell,room,pic.Attributes,false);
            Check(pic.ByTheGame && issue==null,label+" "+issue);
        }
        for(int i=1;i<=3;i++)
        {
            d.Style.SelectedIndex=i;
            Verify(d.Plan.Start,"style-"+i,true);
            Verify(d.Chambers.First(k=>k.Value.Prize!=null).Key,"cache-"+i,true);
        }
        for(int i=0;i<looks.Count;i++)
        {
            d.Appearance.SelectedIndex=i;
            Verify(d.Plan.Start,"cave-look-"+i,true);
        }
        d.Sliders["Details"].Value=100;d.Sliders["Enemies"].Value=100;d.Sliders["Treasure"].Value=100;
        for(int i=0;i<12;i++)
        {
            d.Seed.Value=1701+i;
            d.Style.SelectedIndex=1+i%3;
            foreach(var item in d.Chambers.Take(3))Verify(item.Key,$"seed-{i}-{item.Key}");
        }
        d.Sliders["Details"].Value=64;d.Sliders["Enemies"].Value=45;d.Sliders["Treasure"].Value=30;
        d.Seed.Value=7241;Click(d.RefineButton);
        d.Appearance.SelectedIndex=chosen;
        d.Style.SelectedIndex=0;
        d.Inspect(d.Plan.Start); Ready();
        bool upgrade=Environment.GetCommandLineArgs().Contains("--caveupgrade");
        var mouth=new Avalonia.PixelPoint(18,12);
        if(upgrade)
        {
            Click(d.MoveEntrance);Wait();
            var legacy=d.Picker;Pump(legacy.Pending);Wait();
            legacy.Kind.SelectedIndex=1;Pump(legacy.Pending);Wait();
            legacy.CanvasMap.TestPress(mouth,false);legacy.CanvasMap.TestRelease(mouth);Wait();
            Check(legacy.Use.IsEnabled && legacy.Door==mouth,"Create a portal fixture on clear ground");
            Click(legacy.Use);Ready();
            Check(d.Linked && !d.Site.Arch && d.Door==mouth,"Use the chosen cave portal");
        }
        Click(d.FitButton); Wait(); Snap(d,FileFor("cave-generator"));
        int entry=d.Bank*256+d.Plan.Start;
        int count=d.Plan.Rooms.Count;
        var expected=d.Chambers.ToDictionary();
        foreach(var (cell,baseRoom) in d.Chambers)
        {
            var load=GameEngine.Room(d.Bank*256+cell,baseRoom.Header,baseRoom.Shape);Pump(load);
            var fit=CaveGrowth.Fit(d.Levels[0],cell,baseRoom,(int)d.Seed.Value.Value,(int)d.Sliders["Details"].Value,d.InteriorTheme,load.Result);
            Pump(fit);expected[cell]=fit.Result.Room;
        }
        Click(d.ApplyButton);Ready();
        Check(d.Accepted,"Game loader and all routes validated. "+d.Notice);
        Pump(w.DungeonFinished);Wait();
        var saved=w.TestRoomsJson;
        var book=RoomBook.FromJson(saved);
        Check(book.Places.Single().Kind==Triforge.Modding.PlaceKind.Cave && w.MadeRoomCount==count,"Creates a cave without dungeon keys");
        Check(book.Rooms.All(r=>book.Overlay(r.Id)?.Kind==AtmosphereKind.Spores),"New caverns have spores");
        foreach(var (key,c) in expected)
        {
            int id=(entry&~255)+key;
            Check(w.RoomModel.Get(id).SameAs(c.Shape) && w.TestRoomSprites(id).SequenceEqual(c.Guards),"Chamber "+id.ToString("X"));
            foreach(int side in d.Plan.Sides(key))
            {
                int neighbour=(entry&~255)+DungeonDraft.Next(key,side);
                if(!w.RoomModel.Get(neighbour).Doors.SelectMany(a=>a).Any(b=>(int)b.Side==(side^1)))throw new Exception("Missing return door");
            }
        }
        Check(w.Save(),"Save caverns");
        log($"Entry {entry:X}, connected sides "+string.Join(",",d.Plan.Sides(d.Plan.Start)));
        Snap(w,FileFor("created"));
        Pump(w.UndoStep(true));Wait();
        Check(w.TestRoomsJson==old,"Undo restores room book and atmosphere");
        Pump(w.UndoStep(false));Wait();
        Check(w.TestRoomsJson==saved,"Redo restores rooms, overlays, chests and enemies");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Wait();
        Check(reload.TestRoomsJson==saved,"Reopen cave data unchanged");
        if(upgrade)
        {
            var field=reload.Find(MapKind.Field,1);
            reload.Select(field);Pump(reload.Open(field));Wait();
            var before=reload.FieldTilesNow(1).Cast<int>().ToArray();
            var oldEvents=reload.BookModel.ToJson();
            var exits=reload.BookModel.Events.Where(e=>e.Map==EventBook.MapKey(true,entry) && e.Y==28)
                .Select(e=>e.Pages[0].Commands.Single().N.ToArray()).ToArray();
            Check(exits.Length==2,"Saved cave has both return routes");
            var pending=reload.UpgradeFacades(true);
            Window preview=null;
            for(int n=0;n<150 && !pending.IsCompleted;n++)
            {
                Wait();preview=reload.OwnedWindows.OfType<Window>().FirstOrDefault(o=>o.IsVisible);
                if(preview!=null)break;
            }
            var build=preview?.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.Content as string=="Build them");
            Check(build!=null,"Find the old cave with Bigger cave entrances");
            Snap(preview,FileFor("cave-upgrade"));
            Click(build);Pump(pending);Wait();
            var after=reload.FieldTilesNow(1).Cast<int>().ToArray();
            var newEvents=reload.BookModel.ToJson();
            Check(!before.SequenceEqual(after) && saved==reload.TestRoomsJson,"Upgrade changes the entrance and preserves every furnished room");
            Check(Enumerable.Range(0,2).All(i=>reload.BookModel.Events.Any(e=>e.Map==EventBook.FieldKey(1) &&
                e.X==mouth.X+i && e.Y==mouth.Y && e.Pages[^1].Sprite<0 && MainWindow.GeneratedDoor(e,i,out int target) && target==entry)),
                "Both rock entrance lanes still lead to the same cave");
            Check(exits.All(x=>reload.BookModel.Events.Any(e=>e.Map==EventBook.MapKey(true,entry) && e.Y==28 &&
                e.Pages[0].Commands.Single().N.SequenceEqual(x))),"The original returns are unchanged");
            Pump(reload.UndoStep(true));Wait();
            Check(oldEvents==reload.BookModel.ToJson() && before.SequenceEqual(reload.FieldTilesNow(1).Cast<int>()),"Undo restores portal and terrain");
            Pump(reload.UndoStep(false));Wait();
            Check(newEvents==reload.BookModel.ToJson() && after.SequenceEqual(reload.FieldTilesNow(1).Cast<int>()),"Redo restores cave exterior");
            Check(reload.Save(),"Save upgraded cave");
            var opened=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
            opened.Show();Pump(opened.Ready);Wait();
            Check(opened.TestRoomsJson==saved && opened.BookModel.ToJson()==newEvents &&
                after.SequenceEqual(opened.FieldTilesNow(1).Cast<int>()),"Reopen upgraded cave with the same interior, exits and ground");
            opened.Close();
        }
        var original=RoomBook.FromJson(saved);
        int anchor=expected.Where(k=>d.Plan.Sides(k.Key).Length==1 && k.Key!=d.Plan.Start).Select(k=>(entry&~255)+k.Key).First();
        reload.SketchDungeon(original.Places[0].Name,anchor,0,original.Places[0],0);
        d=reload.DungeonTool;Ready();
        d.Air.SelectedIndex=3;Ready();
        Check(d.Cave && d.Plan.Protected.Contains(entry&255),"Extend cave protects existing chambers");
        Click(d.ApplyButton);Ready();Check(d.Accepted,"Walkable extension. "+d.Notice);Pump(reload.DungeonFinished);Wait();
        var extended=RoomBook.FromJson(reload.TestRoomsJson);
        Check(extended.Rooms.Count>count && original.Rooms.All(r=>extended.Overlay(r.Id)==book.Overlay(r.Id)) &&
              extended.Rooms.Where(r=>original.Room(r.Id)==null).All(r=>extended.Overlay(r.Id)?.Kind==AtmosphereKind.Embers),
              "Only newly carved rooms get the extension's effect");
        Pump(reload.UndoStep(true));Wait();Check(reload.TestRoomsJson==saved,"Undo extension restores existing rooms");
        reload.Close();
        var node=w.Find(MapKind.Room,entry);
        Pump(w.Open(node)); Wait();
        void Edit(AtmosphereKind kind, bool all, bool cancel=false, bool snap=false)
        {
            w.TestPropertiesWindow=win=>
            {
                win.Show();Wait();
                var component=win.GetVisualDescendants().OfType<MainWindow.OverlayEditor>().Single();
                component.Choice.SelectedIndex=(int)kind;component.Amount.Value=65;component.Wind.Value=10;component.Speed.Value=75;
                Wait();
                if(all)Click(win.GetVisualDescendants().OfType<Button>().First(b=>b.Name=="CopyRoomOverlay"));
                if(snap){Wait();Snap(win,FileFor("indoor-properties"));}
                if(cancel)win.Close();else win.TestOk();
            };
            try{Pump(w.EditProperties());Wait();}finally{w.TestPropertiesWindow=null;}
        }
        Edit(AtmosphereKind.Embers,true,true);
        Check(w.TestRoomsJson==saved,"Cancel restores the entire place");
        Edit(AtmosphereKind.Fog,true);
        Check(RoomBook.FromJson(w.TestRoomsJson).Rooms.All(r=>RoomBook.FromJson(w.TestRoomsJson).Overlay(r.Id)?.Kind==AtmosphereKind.Fog),"Apply overlay to all rooms");
        Pump(w.UndoStep(true)); Wait();
        Check(w.TestRoomsJson==saved,"Undo whole-place overlay");
        Edit(AtmosphereKind.Spores,false,false,true);
        Check(RoomBook.FromJson(w.TestRoomsJson).Overlay(entry)?.Amount==65,"Room properties store exact settings");
        Edit(AtmosphereKind.None,false);
        Check(RoomBook.FromJson(w.TestRoomsJson).Overlay(entry)==null,"Disable in this chamber only");
        Pump(w.UndoStep(true));Wait();
        Check(RoomBook.FromJson(w.TestRoomsJson).Overlay(entry)?.Amount==65,"Undo disabling restores effect");
        if(w.PlanShown)w.TestTogglePlan();
        int house=w.TestMakePlace("Hearth",1,w.TestLooks(1).First().Room);Wait();
        Pump(w.Open(w.Find(MapKind.Room,house)));Wait();
        Edit(AtmosphereKind.Dust,false);
        Check(RoomBook.FromJson(w.TestRoomsJson).Overlay(house)?.Kind==AtmosphereKind.Dust,"House dust");
        int dungeon=w.TestMakePlace("Fire vault",0,w.TestLooks(0).First().Room);Wait();
        Pump(w.Open(w.Find(MapKind.Room,dungeon)));Wait();
        Edit(AtmosphereKind.Embers,false);
        Check(RoomBook.FromJson(w.TestRoomsJson).Overlay(dungeon)?.Kind==AtmosphereKind.Embers,"Dungeon embers");
        Check(w.Save(),"Save indoor atmospheres");
        log($"House {house:X}, dungeon {dungeon:X}");
        var savedAll=RoomBook.Beside(assets);
        Check(savedAll.Overlay(house)?.Kind==AtmosphereKind.Dust && savedAll.Overlay(dungeon)?.Kind==AtmosphereKind.Embers &&
            savedAll.Overlay(entry)?.Kind==AtmosphereKind.Spores,"Three independent saved effects");
        w.TestDeletePlace(w.PlaceIdOf(dungeon));Wait();
        Check(RoomBook.FromJson(w.TestRoomsJson).Overlay(dungeon)==null,"Deleting a place clears its room IDs");
        Pump(w.UndoStep(true));Wait();
        Check(RoomBook.FromJson(w.TestRoomsJson).Overlay(dungeon)?.Kind==AtmosphereKind.Embers,"Undo restores the deleted room’s effect");
        var native=new RoomBook();native.SetOverlay(0x104,new(AtmosphereKind.Dust));
        Check(!native.IsEmpty && native.Clone().Overlay(0x104)?.Kind==AtmosphereKind.Dust && native.Rooms.Count==0,
            "Original rooms can store atmosphere without copying or replacing their data");
        native.SetOverlay(0x104,null);Check(native.IsEmpty,"Removing the last effect leaves an empty book");
        Pump(w.Open(w.Find(MapKind.Field,1)));Wait();
        var beforeStack=w.TestRoomsJson;
        var beforeEvents=w.BookModel.ToJson();
        w.StartCaveSketch();d=w.DungeonTool;Ready();
        d.PlaceName.Text="Emberdeep";
        d.Sliders["Rooms"].Value=4;d.FloorCount.Value=3;
        d.Style.SelectedIndex=2;d.Sliders["Treasure"].Value=100;
        d.Sliders["Details"].Value=100;d.Sliders["Enemies"].Value=65;
        d.Air.SelectedIndex=3;Ready();
        Check(d.Levels.Count==3 && d.Levels.Last().Number==-2 && d.Levels.Sum(f=>f.Ways.Count)==4,"Two return stair pairs across three depths");
        Check(d.Levels.All(level=>level.Rooms.Values.All(ch=>ch.Shape.RockWalls)), "Cave graphics on every floor");
        Check(d.Linked && d.Routes().Count(r=>r.Name=="Leave")==2,"Safe overworld entrance and return triggers");
        Click(d.MoveEntrance);Wait();
        var picker=d.Picker;Pump(picker.Pending);Wait();
        Check(picker.Use.IsEnabled && picker.Site.Arch,"Preview a rocky entrance on the actual field");
        Snap(picker,FileFor("mouth"));Click(picker.Use);Wait();Ready();
        var stairId=d.Levels[0].Ways.Keys.First();
        d.Inspect(stairId);Ready();Click(d.FitButton);Wait();
        Snap(d,FileFor("depths"));
        var origin=d.Levels[0].Id(stairId);
        var target=d.Levels[0].Ways[stairId];
        log($"Descending stair {origin:X} to {target:X}. Field gate {d.Door.Value.X},{d.Door.Value.Y}. Linked {d.Site.Arch}");
        Click(d.ApplyButton);Ready();Check(d.Accepted,"All stair, chest and field landings checked. "+d.Notice);
        Pump(w.DungeonFinished);Wait();
        var deep=RoomBook.FromJson(w.TestRoomsJson);
        Check(deep.Places.Last().Floors.Count==3 && deep.Room(origin).TravelHigh[1]==target>>8 &&
            deep.Overlay(target)?.Kind==AtmosphereKind.Embers,"Persisted stair and deep cave atmosphere");
        Check(w.Save(),"Save cave with overworld gate and multiple floors");
        Pump(w.UndoStep(true));Wait();
        Check(w.TestRoomsJson==beforeStack && w.BookModel.ToJson()==beforeEvents,"Undo removes cave, entrance, stairs and events together");
        Pump(w.UndoStep(false));Wait();Check(w.TestRoomsJson==deep.ToJson(),"Redo all cave floors");
    }
}
