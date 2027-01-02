using Avalonia;
using Triforge.Api;
using Triforge.ZeldaGame;
using Avalonia.Controls;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Editor.Controls;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // A construction instance is ordinary native tiles plus editor-only ownership and underlay.
    // The first catalog supports 3x3 rectangles, 3x1 horizontal spans and 1x3 vertical spans.
    private const string KitTerrain="kit:piece";
    private sealed record KitPiece(string Id,PixelRect Bounds,int[,] Sample);
    private PixelRect? _kitStretchTo;
    private KitPiece _kitStretch;
    private bool CanKit=>(_open?.Kind is MapKind.Field or MapKind.Area) && CanMoveTiles && !UpperPainting && !EventsOn && !InRoomObjects && Shapes==null && !_after && !_typesView && !_mirrorView;
    private static IEnumerable<PixelPoint> KitCells(PixelRect b)
    {
        for(int y=b.Y;y<b.Bottom;y++)for(int x=b.X;x<b.Right;x++)yield return new(x,y);
    }
    private static int KitKey(PixelPoint p)=>p.X|(p.Y<<16);
    // Avalonia rectangles include the right/bottom edge in Contains. Tile ownership is half-open.
    private static bool KitContains(PixelRect r,PixelPoint p)=>p.X>=r.X && p.X<r.Right && p.Y>=r.Y && p.Y<r.Bottom;
    private bool KitSample(int[,] a)=>a!=null && ((a.GetLength(0),a.GetLength(1)) is (1,3) or (3,1) or (3,3)) &&
        a.Cast<int>().All(t=>t>=0 && t<_tiles.GameCount && PictureOf(t)!=null);
    private static int KitSize(int n)=>n==1?1:3;
    private static bool KitFits(int[,] a,PixelRect r)=>r.Width>=KitSize(a.GetLength(1)) && r.Height>=KitSize(a.GetLength(0)) &&
        (a.GetLength(1)!=1 || r.Width==1) && (a.GetLength(0)!=1 || r.Height==1) && (long)r.Width*r.Height<=4096;
    private static int KitTile(int[,] a,PixelRect r,PixelPoint p)=>a[
        a.GetLength(0)==1 || p.Y==r.Y?0:p.Y==r.Bottom-1?2:1,
        a.GetLength(1)==1 || p.X==r.X?0:p.X==r.Right-1?2:1];
    private static int[,] KitReadSample(int[,] t,PixelRect r)
    {
        int h=KitSize(r.Height),w=KitSize(r.Width);var sample=new int[h,w];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)sample[y,x]=t[y==2?r.Bottom-1:r.Y+y,x==2?r.Right-1:r.X+x];
        return sample;
    }
    private Dictionary<int,DecorBook.Mark> KitMarks()=>_decor.Depth.GetValueOrDefault(DepthKey)??new();
    private KitPiece KitAt(PixelPoint p)
    {
        if(!CanKit)return null;
        var marks=KitMarks();var m=marks.GetValueOrDefault(KitKey(p));
        if(m is not {Terrain:KitTerrain,Stamp:not null})return null;
        var cells=marks.Where(k=>k.Value.Terrain==KitTerrain && k.Value.Stamp==m.Stamp).Select(k=>new PixelPoint(k.Key&65535,k.Key>>16)).ToArray();
        if(cells.Length==0)return null;
        var r=new PixelRect(cells.Min(q=>q.X),cells.Min(q=>q.Y),cells.Max(q=>q.X)-cells.Min(q=>q.X)+1,cells.Max(q=>q.Y)-cells.Min(q=>q.Y)+1);
        if(r.Width*r.Height!=cells.Length || (r.Width!=1 && r.Width<3) || (r.Height!=1 && r.Height<3) || r.Right>Painted.GetLength(1) || r.Bottom>Painted.GetLength(0))return null;
        var sample=KitReadSample(Painted,r);
        if(!KitSample(sample) || !KitFits(sample,r) || cells.Any(q=>marks[KitKey(q)].Tile!=Painted[q.Y,q.X] || marks[KitKey(q)].Under<0 || Painted[q.Y,q.X]!=KitTile(sample,r,q)))return null;
        return new(m.Stamp,r,sample);
    }
    private PixelRect? KitChosenBounds()
    {
        if(!CanKit || _selTiles is not {} r || _selEvents.Count!=0 || _selItems.Count!=0)return null;
        var marks=KitMarks();var a=marks.GetValueOrDefault(KitKey(new(r.X,r.Y)));
        var z=marks.GetValueOrDefault(KitKey(new(r.Right-1,r.Bottom-1)));
        return a is {Terrain:KitTerrain,Stamp:not null} && z?.Terrain==KitTerrain && z.Stamp==a.Stamp?r:null;
    }
    private KitPiece KitSelected()=>_selTiles is {} r && _selEvents.Count==0 && _selItems.Count==0 && KitAt(new(r.X,r.Y)) is {} piece && piece.Bounds==r?piece:null;
    private bool KitIntersect(PixelRect r)
    {
        if(!CanKit)return false;
        var t=Painted;   // (a mark whose tile was drawn over since is worth nothing)
        return KitMarks().Any(m=>m.Value.Terrain==KitTerrain && new PixelPoint(m.Key&65535,m.Key>>16) is var p && KitContains(r,p) &&
            p.Y<t.GetLength(0) && p.X<t.GetLength(1) && t[p.Y,p.X]==m.Value.Tile);
    }
    private bool SelectKit(PixelPoint p)
    {
        if(KitAt(p) is not {} piece)return false;
        _selEvents.Clear();_selItems.Clear();_selTiles=piece.Bounds;SyncChosen();OpenInspector(SideTab.Edit);return true;
    }
    private string KitProblem(KitPiece old,int[,] sample,PixelRect target)
    {
        if(!CanKit || !KitSample(sample))return "Choose 3 × 3, 3 × 1 or 1 × 3 of this map's own game tiles.";
        if(!KitFits(sample,target) || target.X<0 || target.Y<0 || target.Right>Painted.GetLength(1) || target.Bottom>Painted.GetLength(0))return "Keep both end caps, a repeat section and the map bounds.";
        var marks=KitMarks();var upper=UpperOf(OpenKey);int ground=GroundOf(OpenKey);
        foreach(var cell in KitCells(target))
        {
            if(upper[cell.Y,cell.X]>=0 || _events.Any(e=>e.X==cell.X && e.Y==cell.Y))return "A stretchable piece cannot go over upper-layer tiles, entrances or events.";
            if(_project.Start is {Room:null} start && _open.Kind==MapKind.Field && start.Map==_open.Id && start.X==cell.X && start.Y==cell.Y)return "Keep the player start clear.";
            if(old!=null && KitContains(old.Bounds,cell))continue;
            if(marks.ContainsKey(KitKey(cell)))return "The footprint overlaps another piece or painted terrain.";
            // Creation is a deliberate selection; expansion must never consume nearby raw manual tiles.
            if(old!=null && Painted[cell.Y,cell.X]!=ground)return "Resize blocked by a neighboring tile. Clear or detach it deliberately first.";
        }
        return null;
    }
    private bool PutKit(KitPiece old,int[,] sample,PixelRect target)
    {
        var problem=KitProblem(old,sample,target);if(problem!=null){_state.Text=problem;return false;}
        var before=new Dictionary<int,DecorBook.Mark>(KitMarks());var marks=new Dictionary<int,DecorBook.Mark>(before);
        var changes=new Dictionary<PixelPoint,int>();string id=old?.Id??Guid.NewGuid().ToString("N");
        if(old!=null)foreach(var p in KitCells(old.Bounds)){changes[p]=marks[KitKey(p)].Under;marks.Remove(KitKey(p));}
        foreach(var p in KitCells(target))
        {
            int under=changes.GetValueOrDefault(p,Painted[p.Y,p.X]),tile=KitTile(sample,target,p);
            changes[p]=tile;marks[KitKey(p)]=new(tile,0,KitTerrain,id,Under:under);
        }
        if(!CommitKit(old==null?"Place stretchable piece":"Resize stretchable piece",before,marks,changes))return false;
        _selTiles=target;SyncChosen();_state.Text=$"Stretchable piece: {target.Width} × {target.Height} tiles. Drag its handles to resize it.";return true;
    }
    private bool CommitKit(string label,Dictionary<int,DecorBook.Mark> before,Dictionary<int,DecorBook.Mark> marks,Dictionary<PixelPoint,int> changes)
    {
        var step=Begin(label,Array.Empty<string>(),session:false);string key=$"tiles:{OpenKey}",depth="depth:"+DepthKey;
        step.Before[key]=(int[,])Painted.Clone();step.Before[depth]=before;
        Apply(changes.Select(c=>(c.Key.X,c.Key.Y,c.Value)));
        try {StoreTiles(OpenKey,_work[OpenKey]);}
        catch(TableFullException e)
        {
            var original=(int[,])step.Before[key];Apply(changes.Keys.Select(p=>(p.X,p.Y,original[p.Y,p.X])));StoreTiles(OpenKey,_work[OpenKey]);_state.Text=e.Message;return false;
        }
        PutDepth(DepthKey,marks);step.After[key]=(int[,])Painted.Clone();step.After[depth]=marks;Push(step);return true;
    }
    private void PlaceKitFromSelection()
    {
        if(!CanKit || _selTiles is not {} target || !KitSample(_brush)){_state.Text="Right-drag over 3 × 3, 3 × 1 or 1 × 3 game tiles, then choose Select (S) and drag over the place for the piece.";return;}
        PutKit(null,_brush,target);
    }
    private void RemoveKit(bool detach)
    {
        if(KitSelected() is not {} piece){_state.Text="Click a stretchable piece that is still whole.";return;}
        var before=new Dictionary<int,DecorBook.Mark>(KitMarks());var marks=new Dictionary<int,DecorBook.Mark>(before);var changes=new Dictionary<PixelPoint,int>();
        foreach(var p in KitCells(piece.Bounds)){if(!detach)changes[p]=marks[KitKey(p)].Under;marks.Remove(KitKey(p));}
        if(CommitKit(detach?"Turn stretchable piece into tiles":"Remove stretchable piece",before,marks,changes)){ClearSelection();_state.Text=detach?"Now these are plain tiles; they look the same.":"Piece removed. The ground under it is back.";}
    }
    private void DetachTouchedKit()
    {
        if(!CanKit || _selTiles is not {} r)return;
        var before=new Dictionary<int,DecorBook.Mark>(KitMarks());var marks=new Dictionary<int,DecorBook.Mark>(before);
        var ids=before.Where(k=>k.Value.Terrain==KitTerrain && KitContains(r,new(k.Key&65535,k.Key>>16))).Select(k=>k.Value.Stamp).ToHashSet();
        foreach(var k in before.Where(k=>k.Value.Terrain==KitTerrain && ids.Contains(k.Value.Stamp)).Select(k=>k.Key))marks.Remove(k);
        if(ids.Count>0 && CommitKit("Turn stretchable pieces into tiles",before,marks,new())){ClearSelection();_state.Text="Now these are plain tiles; they look the same.";}
    }
    private Control KitCard(KitPiece piece)
    {
        var stack=new StackPanel{Spacing=6};var sample=piece?.Sample??_brush;
        stack.Children.Add(Head(piece==null?"Stretchable piece":"This stretchable piece"));
        if(KitSample(sample))
        {
            int h=sample.GetLength(0),w=sample.GetLength(1);var pic=new Picture(w*16,h*16);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)GameEngine.Blit(pic,PictureOf(sample[y,x]),x*16,y*16);
            stack.Children.Add(new Image{Source=Bitmaps.From(pic),Width=96,Height=96,Stretch=Stretch.Uniform});
        }
        Button Action(string title,Action run){var b=new Button{Content=title,Name=title=="Place stretchable piece"?"KitPlace":title=="Turn into plain tiles"?"KitDetach":"KitRemove",HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Stretch};b.Click+=(_,_)=>run();return b;}
        if(piece==null)
        {
            stack.Children.Add(Muted("Made of 3 × 1, 1 × 3 or 3 × 3 tiles: the middle repeats, the ends stay."));
            var place=Action("Place stretchable piece",PlaceKitFromSelection);place.IsEnabled=KitSample(_brush) && _selTiles is {} r && KitFits(_brush,r) && !KitIntersect(r);stack.Children.Add(place);
            if(_selTiles is {} target && KitIntersect(target))stack.Children.Add(Action("Detach intersecting pieces",DetachTouchedKit));
        }
        else
        {
            stack.Children.Add(Muted($"{piece.Bounds.Width} x {piece.Bounds.Height} tiles. Drag the gold edge handles to resize. The original ground is retained."));
            stack.Children.Add(Action("Turn into plain tiles",()=>RemoveKit(true)));stack.Children.Add(Action("Remove piece",()=>RemoveKit(false)));
        }
        return stack;
    }
    private List<(string Name,Point At)> KitHandles()
    {
        var list=new List<(string,Point)>();if(_tool!=PaintTool.Select || KitChosenBounds() is not {} r)return list;
        bool wide=r.Width>1,tall=r.Height>1;
        if(wide)list.Add(("r",new Point(r.Right*16,(r.Y+r.Height/2.0)*16)));
        if(tall)list.Add(("b",new Point((r.X+r.Width/2.0)*16,r.Bottom*16)));
        if(wide&&tall)list.Add(("rb",new Point(r.Right*16,r.Bottom*16)));
        return list;
    }
    private void KitDrag(PixelPoint c)
    {
        if(_kitStretch is not {} piece)return;
        var r=piece.Bounds;int w=_handle.Contains('r')?Math.Clamp(c.X-r.X+1,3,Painted.GetLength(1)-r.X):r.Width;
        int h=_handle.Contains('b')?Math.Clamp(c.Y-r.Y+1,3,Painted.GetLength(0)-r.Y):r.Height;
        var target=new PixelRect(r.X,r.Y,w,h);if(_kitStretchTo==target)return;
        _kitStretchTo=target;_map.Band=target;_map.Handles=null;
        var problem=KitProblem(piece,piece.Sample,target);
        _state.Text=problem??$"{w} × {h} tiles. Let go to keep this size.";
        if(problem!=null){_map.Floating=null;return;}
        // Draw a reversible preview including the old footprint, so shrinking restores the underlay visually.
        var area=new PixelRect(r.X,r.Y,Math.Max(r.Width,w),Math.Max(r.Height,h));
        var pic=new Picture(area.Width*16,area.Height*16);var marks=KitMarks();
        foreach(var p in KitCells(area))
        {
            int tile=KitContains(target,p)?KitTile(piece.Sample,target,p):KitContains(r,p)?marks[KitKey(p)].Under:Painted[p.Y,p.X];
            if(PictureOf(tile) is {} px)GameEngine.Blit(pic,px,(p.X-area.X)*16,(p.Y-area.Y)*16);
        }
        _map.Floating=Bitmaps.From(pic);_map.FloatingRect=new Rect(area.X*16,area.Y*16,pic.Width,pic.Height);_map.LiftOffset=default;
    }
    internal PixelRect? TestKitBounds=>KitSelected()?.Bounds;
    internal int TestKitGround=>GroundOf(OpenKey);
    internal string TestKitStatus=>_state.Text;
    internal int[,] TestKitSample(bool rectangle)
    {
        // The disposable fixture uses Link's House (look 0x2c). Sample its original roof and cliff,
        // not synthetic assets, so the screenshot demonstrates the real native tile workflow.
        if(LookArea==0x2c)
        {
            var source=_maps.Tiles(0x2c,MapCatalog.IsLarge(0x2c));
            var region=rectangle?new PixelRect(9,11,6,6):new PixelRect(6,22,11,1);
            var nativeSample=KitReadSample(source,region);
            if(KitSample(nativeSample) && nativeSample.Cast<int>().Distinct().Count()>1)return nativeSample;
        }
        var list=_openPicture.Objects.OrderByDescending(o=>o.Kind.Contains("Wall") || o.Kind.Contains("Fence") || o.Kind.Contains("Building"));
        foreach(var o in list)
        {
            var a=o.Stamp;int h=a.GetLength(0),w=a.GetLength(1);if(w<3 || rectangle && h<3 || !rectangle && h!=1)continue;
            var sample=KitReadSample(a,new PixelRect(0,0,w,rectangle?h:1));
            if(KitSample(sample) && sample.Cast<int>().Distinct().Count()>1)return sample;
        }
        var native=_openPicture.PaletteIds.Where(t=>t>=0 && t<_tiles.GameCount && PictureOf(t)!=null).Distinct().Take(9).ToArray();
        var fallback=new int[rectangle?3:1,3];for(int y=0;y<fallback.GetLength(0);y++)for(int x=0;x<3;x++)fallback[y,x]=native[(y*3+x)%native.Length];return fallback;
    }
    private void KitRelease()
    {
        var old=_kitStretch;var target=_kitStretchTo;_kitStretch=null;_kitStretchTo=null;_handle=null;_map.Floating=null;_map.Band=null;
        if(old!=null && target is {} r && r!=old.Bounds)PutKit(old,old.Sample,r);ShowRoomBoxes();
    }
}
