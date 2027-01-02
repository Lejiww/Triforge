using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal DecorBook.Group ActiveGroup;
    private Avalonia.Media.Imaging.WriteableBitmap _groupGhost;
    private readonly List<PixelPoint> _roomPoints = new();
    private PixelPoint _roomAnchor, _roomIndex;
    private int _groupRoom, _groupLayer;
    private DecorBook.Group _dragGroup;
    private static int Code(RoomObject o) => (o.B0 << 16) | (o.B1 << 8) | o.B2;
    internal sealed record Batch(int Foot, List<Ent> Items);

    private Control RoomBrushControls()
    {
        var save = new Button { Content = "Make a stamp of the selection    J", HorizontalAlignment = HorizontalAlignment.Stretch };
        save.Click += (_,_) => _ = CaptureGroup();
        var panel = new StackPanel { Spacing = 4, Margin = new Thickness(4,0,4,4), Children = {
            save, Muted("A stamp puts several pieces down as one. Select (S), then Shift-drag around the pieces."), SortBox(true) } };
        foreach (var group in _decor.Groups.Where(StampFitsRoom))
        {
            var b = new Button { Content = new TextBlock { Text = group.Name, TextTrimming = TextTrimming.CharacterEllipsis }, HorizontalAlignment = HorizontalAlignment.Stretch };
            ToolTip.SetTip(b,$"{group.Parts.Count} pieces · {group.Width} × {group.Height} · Right-click to remove");
            b.Click += (_,_) => _ = UseGroup(group);
            var remove = new MenuItem { Header = "Remove from room stamps" };
            remove.Click += (_,_) => DecorStep("Remove room stamp", () => _decor.Groups.Remove(group));
            b.ContextMenu = new ContextMenu { Items = { remove } };
            panel.Children.Add(b);
        }
        return panel;
    }

    private bool StampFitsRoom(DecorBook.Group group) => group.Style == _props.Header(_open.Id)[2] ||
        group.Parts.Count > 0 && group.Parts.All(p => RoomLook.CanCarryArt(p.Family, p.Id) && RoomLook.Art(p.Look) != null);

    internal void TestGroupSelection(List<RoomItem> items) { _selItems.Clear(); _selItems.AddRange(items); SyncChosen(); }

    internal async Task CaptureGroup(string given = null)
    {
        if (!InRoomObjects || EventsOn || _painting) return;
        var items = _selItems.Where(i => i.Kind == RoomItemKind.Object && RoomItemThere(i) && i.Layer == Math.Max(0,_roomLayer)).OrderBy(i=>i.Index).ToList();
        if (items.Count == 0)
        {
            _state.Text = "Press V, Shift-drag around objects on this layer, then press J. Doors, torches and pushable blocks stay separate.";
            SetTool(PaintTool.Select);
            return;
        }
        int l = items.Min(i=>i.X)/8, t = items.Min(i=>i.Y)/8;
        int width = items.Max(i=>(i.X+i.W)/8)-l, height = items.Max(i=>(i.Y+i.H)/8)-t;
        if (width < 1 || height < 1 || width > 64 || height > 64) { _state.Text = "Choose a smaller group."; return; }
        var work = ReadWork(_open.Id);
        var parts = items.Select(i => {
            var e = work.Layers[i.Layer][i.Index]; var o = e.O;
            var art = o.Look ?? (RoomLook.CanCarryArt(RoomObjectBytes.Family(o), RoomObjectBytes.Id(o)) ? LocalRoomArt : null);
            return new DecorBook.Part(o.X-l,o.Y-t,RoomObjectBytes.Family(o),RoomObjectBytes.Id(o),
                RoomObjectBytes.SizeX(o),RoomObjectBytes.SizeY(o),i.W/8,i.H/8,i.X/8-o.X,i.Y/8-o.Y,e.Chest,e.Pot,art?.ToString());
        }).ToList();
        var name = given ?? await Dialogs.AskText(this, "Room stamp", $"Keep {items.Count} objects from this layer. Doors, torches, blocks and events stay separate.", $"Stamp {_decor.Groups.Count+1}", "Keep and paint");
        if (string.IsNullOrWhiteSpace(name)) return;
        var group = new DecorBook.Group(name.Trim(),width,height,parts,_props.Header(_open.Id)[2]);
        DecorStep("Keep room stamp", () => _decor.Groups.Insert(0,group));
        await UseGroup(group);
    }

    internal async Task UseGroup(DecorBook.Group g)
    {
        if (!InRoomObjects || EventsOn || g.Width is < 1 or > 64 || g.Height is < 1 or > 64) return;
        int room = _open.Id, layer = Math.Max(0,_roomLayer);
        var pic = await GameEngine.Run(() => {
            var image = new Picture(g.Width*8,g.Height*8);
            foreach (var part in g.Parts)
            {
                var obj = Game.Graphics.Object(room,part.Family,part.Id,part.Sx,part.Sy,layer==1?1:0,RoomLook.Art(part.Look));
                if (obj.IsEmpty) continue;
                for (int y=0; y<obj.H*8; y++) for (int x=0; x<obj.W*8; x++)
                {
                    int u=(part.X+obj.X0)*8+x, v=(part.Y+obj.Y0)*8+y;
                    if ((uint)u>=image.Width || (uint)v>=image.Height) continue;
                    uint c=obj.Rgba[y*obj.W*8+x]; if ((c>>24)==0) continue;
                    int i=4*(v*image.Width+u);
                    image.Bgra[i]=(byte)(c>>16); image.Bgra[i+1]=(byte)(c>>8); image.Bgra[i+2]=(byte)c; image.Bgra[i+3]=(byte)(c>>24);
                }
            }
            return image;
        });
        if (!InRoomObjects || _open.Id != room || EventsOn || layer != Math.Max(0,_roomLayer)) return;
        ClearSelection(); _placing = null; _brushPiece = null; _doorBrush = false; _templateBrush = null;
        ActiveGroup = g; _groupGhost = Bitmaps.From(pic);
        SetTool(PaintTool.Pencil);
        UpdateGhost(); UpdateHint(); ShowTab(SideTab.Place);
        _state.Text = $"{g.Name} · drag to repeat, or T to fill a shape. Save to keep the stamp.";
    }

    private void StartGroup(PixelPoint c)
    {
        _routed = 'j'; _painting = true;
        _roomPoints.Clear(); _roomAnchor = c; _roomIndex = default;
        _dragGroup = ActiveGroup; _groupRoom = _open.Id; _groupLayer = Math.Max(0,_roomLayer);
        DragGroup(c);
    }
    private void DragGroup(PixelPoint c)
    {
        if (_dragGroup == null) return;
        int w = _dragGroup.Width, h = _dragGroup.Height;
        var to = new PixelPoint((c.X-_roomAnchor.X)/w,(c.Y-_roomAnchor.Y)/h);
        foreach (var i in LineCells(_roomIndex,to))
        {
            var p = new PixelPoint(_roomAnchor.X+i.X*w,_roomAnchor.Y+i.Y*h);
            if (p.X >= 0 && p.Y >= 0 && p.X+w <= 64 && p.Y+h <= 64 && !_roomPoints.Contains(p)) _roomPoints.Add(p);
        }
        _roomIndex=to;
        _map.Boxes = _roomPoints.Select(p => new PixelGrid.Box(p.X*8,p.Y*8,w*8,h*8,kChosenColor,true)).ToList();
    }
    private void EndGroup(PixelPoint c)
    {
        DragGroup(c); _painting = false; ShowRoomBoxes();
        var g = _dragGroup; _dragGroup = null;
        if (g == null || !InRoomObjects || _open.Id != _groupRoom || _groupLayer != Math.Max(0,_roomLayer)) return;
        var batches = _roomPoints.Select(p=>BatchAt(g,p)).Where(b=>b!=null).ToList();
        if (batches.Count == 0) { _state.Text = "The stamp needs more space inside the room."; return; }
        _ = CommitBatches(batches,"Stamp "+g.Name);
    }

    private static Batch BatchAt(DecorBook.Group group, PixelPoint p)
    {
        var parts = new List<Ent>();
        foreach (var a in group.Parts)
        {
            int x=p.X+a.X, y=p.Y+a.Y;
            if (x<0 || x>RoomObjectBytes.MaxX(a.Family) || y<0 || y>63) return null;
            var o=RoomObjectBytes.Make(a.Family,a.Id,x,y,a.Sx,a.Sy) with {Look=RoomLook.Art(a.Look)};
            if (o.X!=x || o.Y!=y) return null;
            parts.Add(new Ent { O=o, Chest=a.Chest, Pot=a.Pot });
        }
        return new(p.Y+group.Height,parts);
    }

    // Reorder only intact groups previously created by this tool. The order of
    // unmarked room commands (including floors and structural walls) stays fixed.
    private List<DecorBook.Run> MergeBatches(Work work, List<Batch> added, int layer, bool sort)
    {
        var list = work.Layers[layer];
        string key = $"{_open.Id}/{layer}";
        var runs = new List<DecorBook.Run>();
        var batches = new List<Batch>();
        if (_decor.Runs.TryGetValue(key,out var old))
            foreach (var run in old.OrderByDescending(r=>r.Start))
            {
                if (run.Start < 0 || run.Start+run.Bytes.Length > list.Count || !list.Skip(run.Start).Take(run.Bytes.Length).Select(e=>Code(e.O)).SequenceEqual(run.Bytes)) continue;
                if (!sort) { runs.Add(run); continue; }
                batches.Insert(0,new(run.Foot,list.GetRange(run.Start,run.Bytes.Length)));
                list.RemoveRange(run.Start,run.Bytes.Length);
            }
        batches.AddRange(added);
        foreach (var b in sort ? batches.OrderBy(b=>b.Foot).ToList() : batches)
        {
            runs.Add(new(list.Count,b.Foot,b.Items.Select(e=>Code(e.O)).ToArray()));
            list.AddRange(b.Items);
        }
        return runs;
    }

    private async Task CommitBatches(List<Batch> added, string label, bool structure=false)
    {
        int room = _open.Id, layer = Math.Max(0,_roomLayer);
        if (added.Count == 0) return;
        if (_layerHidden[layer] || _layerLocked[layer]) { _state.Text="Show and unlock this layer first."; return; }
        if (added.Sum(b=>b.Items.Count)>256) { _state.Text="Too many room pieces. Use a smaller shape."; return; }
        bool sort = SortStamps;
        await _gate.WaitAsync();
        try
        {
            if (!InRoomObjects || _open.Id != room) return;
            List<DecorBook.Run> runs=null;
            ClearSelection();
            await RoomChangeNow(work => {
                if (structure) work.Layers[layer].AddRange(added.SelectMany(b=>b.Items));
                else runs=MergeBatches(work,added,layer,sort);
                return true;
            },label,alsoDo: () => { if (runs != null) _decor.Runs[$"{room}/{layer}"]=runs; }, includeBrushes: !structure);
        }
        finally { _gate.Release(); }
    }
}
