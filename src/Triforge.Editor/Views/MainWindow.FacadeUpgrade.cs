using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // A travel vortex, house, cave, story marker or custom script is never
    // enough evidence. Require the editor's exact entrance and paired exit.
    internal static bool GeneratedDoor(ScriptEvent e,int lane,out int room)
    {
        room=-1;
        if(
           e.Name?.StartsWith("Enter · ",StringComparison.Ordinal)!=true || e.Pages.Count is <1 or >2 ||
           e.Pages.Any(p=>p.GameBehavior || p.Move!=EventMove.Fixed))return false;
        if(e.Pages.Count==2 && (e.Pages[0].Trigger!=EventTrigger.Action ||
           e.Pages[0].Commands.Any(c=>c.Op!="text") || e.Pages[0].Sprite is not (-1 or (int)SpriteId.CrystalSwitch)))return false;
        var page=e.Pages[^1];
        if(page.Trigger!=EventTrigger.Touch || page.Priority!=EventPriority.Below ||
           page.Sprite is not (-1 or (int)SpriteId.Whirlpool) ||
           page.Commands is not [{Op:"transfer"} t] || t.Arg(0)!=2 || t.Arg(2)!=15+lane || t.Arg(3)!=26)return false;
        room=t.Arg(1);
        return true;
    }

    internal sealed record OldEntrance(PixelPoint Point,int First,ScriptEvent Left,ScriptEvent Right,int Width,Sanctum Theme,CaveCut Cut=default);
    internal static List<OldEntrance> FindOldEntrances(int id,int[,] floor,EventBook copy,RoomBook rooms,
        Dictionary<int,DecorBook.Mark> marks,Func<HashSet<int>,DungeonSite> inspect,bool caves=false)
    {
        int h=floor.GetLength(0),w=floor.GetLength(1);
        string field=EventBook.FieldKey(id);
        var local=copy.Events.Where(e=>e.Map==field).ToLookup(e=>new PixelPoint(e.X,e.Y));
        var occupied=new HashSet<PixelPoint>();
        var result=new List<OldEntrance>();
        foreach(var group in local)
        {
            var at=group.Key;
            if(group.Count()!=1 || !GeneratedDoor(group.First(),0,out int first) ||
               rooms.Room(first) is not {} room || rooms.Place(room.Place) is not {} place)continue;
            if(caves?place.Kind!=Triforge.Modding.PlaceKind.Cave:
                place.Kind!=Triforge.Modding.PlaceKind.Dungeon || place.RockWalls)continue;
            var left=group.First();
            var next=local[new(at.X+1,at.Y)];
            if(next.Count()>1)continue;
            var right=next.FirstOrDefault();
            if(right!=null && (!GeneratedDoor(right,1,out int other) || other!=first))continue;
            bool portal=left.Pages[^1].Sprite==(int)SpriteId.Whirlpool;
            if(right==null && (!portal || !string.IsNullOrEmpty(left.Pages[^1].SelfSwitch)))continue;
            bool Exit(int lane)=>copy.Events.Any(e=>e.Map==EventBook.MapKey(true,first) && e.X==15+lane && e.Y==28 &&
                e.Name?.StartsWith("Leave · ",StringComparison.Ordinal)==true && e.Pages is [{Trigger:EventTrigger.Touch,Commands:[{Op:"transfer"} t]}] &&
                t.Arg(0)==3 && t.Arg(1)==id && (t.Arg(2)==at.X || t.Arg(2)==at.X+lane) && t.Arg(3)-at.Y is >=1 and <=3);
            if(!Exit(0) || !Exit(1))continue;
            int[] prior=marks.Where(m=>m.Value.Stamp=="dungeon:"+first).Select(m=>m.Key).ToArray();
            bool legacy=caves && prior.Length==18 && at.X>=2 && at.X+3<w && at.Y>=5 &&
                Enumerable.Range(at.X-1,4).All(x=>prior.Contains((at.Y-4)<<16|x));
            if(prior.Length!=0)
            {
                if(portal || !legacy && prior.Length!=14 || !Panels(at).All(t=>prior.Contains(t.Y<<16|t.X)) ||
                    prior.Any(i=>(i&65535)>=w || (uint)(i>>16)>=h || marks[i].Terrain!="dungeon:gate" ||
                        marks[i].Tile!=floor[i>>16,i&65535] || marks[i].Under<0))continue;
                foreach(int key in prior)floor[key>>16,key&65535]=marks[key].Under;
            }
            else if(!portal)continue;
            var ignore=new HashSet<int>{left.Id};
            if(right!=null)ignore.Add(right.Id);
            var site=inspect(ignore);
            // Retain the existing doorway itself, and a bypass in front
            // of the trigger so closing the back cannot split a route.
            bool Overlap(int size)=>occupied.Any(p=>p.X>=at.X-size/2 && p.X<=at.X+size/2+1 &&
                p.Y>=at.Y-FrontDepth(size)-1 && p.Y<=at.Y+1);
            var cut=caves?CutAt(site,at):default;
            if(legacy)cut=prior.All(i=>site.Clear[i>>16,i&65535])?new(6,4,false,true):default;
            int width=caves?(cut.Width>0 && !Overlap(cut.Width)?cut.Width:0):
                FrontSizes.FirstOrDefault(size=>(size>4 || portal) && FitsFront(site,at,size) && !Overlap(size));
            if(width==0)
            {
                foreach(int key in prior)floor[key>>16,key&65535]=marks[key].Tile;
                continue;
            }
            foreach(var (x,y,_) in Panels(at,width))occupied.Add(new(x,y));
            var relief=room.Relief;
            if(caves && relief==null)relief=rooms.Rooms.FirstOrDefault(t=>t.Place==room.Place && t.Relief!=null)?.Relief;
            var theme=relief is {} r?(caves?Sanctum.Caves:Sanctum.Halls).FirstOrDefault(t=>t.Motif==r.Motif && t.Warped==r.Warped):null;
            result.Add(new(at,first,left,right,width,theme,cut));
        }
        return result;
    }

    internal static void FinishDoor(EventBook copy,ScriptEvent left,ScriptEvent right)
    {
        if(right==null)
        {
            // A legacy marker was a single proximity event. Its
            // second stair needs the same lock and destination.
            right=EventBook.FromJson(new EventBook{Events=[left]}.ToJson()).Events.Single();
            right.Id=copy.NewEventId();right.X++;
            right.Pages[^1].Commands[0].N[2]=16;
            copy.Events.Add(right);
        }
        left.Pages[^1].Sprite=right.Pages[^1].Sprite=-1;
    }

    private bool _checkingFronts;
    internal async Task UpgradeFacades(bool caves=false)
    {
        string label=caves?"cave entrances":"dungeon entrances";
        if(_checkingFronts || _painting || _bookBroken || _worldBroken)return;
        if(_open is not {Kind:MapKind.Field} node)
        {
            _state.Text=$"Open an outside map of your own to make its {label} bigger.";return;
        }
        _checkingFronts=true;
        try
        {
            var position=Position;
            var copy=_book.Clone();
            var floor=(int[,])FieldTilesNow(node.Id).Clone();
            var marks=_decor.Depth.GetValueOrDefault($"{FieldKey(node.Id)}/0/{floor.GetLength(1)}/{floor.GetLength(0)}")??new();
            var sites=FindOldEntrances(node.Id,floor,copy,_places,marks,
                ignored=>GateSite(node,true,existingDoors:ignored,underlay:floor,cave:caves),caves);
            if(sites.Count==0)
            {
                _state.Text=$"No generated {label} on this map have room to grow.";return;
            }
            var parts=caves?null:await ShapeWindow.LoadMasonry();
            var small=!caves && sites.Any(s=>s.Width==4)?await StoneGate():null;
            var pic=(await GameEngine.Area(_project.Map(node.Id).Look,floor,OwnOf(node.Id))).Picture;
            var site=new DungeonSite(node,FieldKey(node.Id),EventBook.FieldKey(node.Id),true,[],null);
            var fronts=new List<Facade>();
            foreach(var e in sites)
            {
                var front=caves?FitCave(site,pic,e.Point,e.Cut,e.Theme,e.First):
                    new Facade(e.Point,FitGate(pic,e.Point,e.Width==4?small:
                        ShapeWindow.DungeonFront(parts,e.Width,e.Theme,fronts.Count)),e.First);
                fronts.Add(front);
                var art=front.Insets?FitGate(pic,e.Point,front.Art):front.Art;
                foreach(var (x,y,k) in Panels(e.Point,e.Width))
                    if(art[k]!=null)GameEngine.Blit(pic,art[k],16*x,16*y);
                FinishDoor(copy,e.Left,e.Right);
            }
            if(_open!=node || Position!=position || _painting)return;
            using var bitmap=Bitmaps.From(pic);
            var ok=new Button{Content="Build them"};ok.Classes.Add("accent");
            var cancel=new Button{Content="Cancel",IsCancel=true};
            var bar=new StackPanel{Orientation=Orientation.Horizontal,Spacing=12,Margin=new(0,10,0,0),
                Children={cancel,ok,new TextBlock{Text=$"{sites.Count} entrances   ·   {fronts.Count(f=>f.Insets)} recessed   ·   One undo step",VerticalAlignment=VerticalAlignment.Center}}};
            DockPanel.SetDock(bar,Dock.Bottom);
            var image=new Image{Source=bitmap,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapInterpolationMode(image,Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            var dlg=new Window{Title=(caves?"Cave entrances":"Dungeon facades")+"  ·  "+node.Name,Width=850,Height=720,Background=Ui.Bg,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,
                Content=new DockPanel{Margin=new(16),Children={bar,image}}};
            ok.Click+=(_,_)=>dlg.Close(true);cancel.Click+=(_,_)=>dlg.Close(false);
            if(!await dlg.ShowDialog<bool>(this) || _open!=node || Position!=position || _painting)return;
            var step=Begin("Build "+label,["book","decor",$"tiles:{site.Key}",$"upper:{site.Key}"],node,session:false);
            try
            {
                var change=StampGates(site,fronts);
                _book=copy;
                foreach(var key in step.Before.Keys)step.After[key]=Capture(key);
                if(change.After!=null)
                {
                    step.Before["blends"]=change.Before;step.After["blends"]=change.After;
                    RestoreSheet(change.After);
                }
                step.RedrawTerrain=true;Push(step);
            }
            catch
            {
                if(step.Before.Remove("blends",out var sheet))RestoreSheet((SheetState)sheet);
                await Revert(step);throw;
            }
            await Redraw();
            _state.Text=$"Built {sites.Count} {label}. Ctrl+Z restores the previous entrances.";
        }
        catch(Exception ex){await Dialogs.Ask(this,caves?"Cave entrances":"Dungeon facades",ex.Message,"Close");}
        finally{_checkingFronts=false;}
    }
}
