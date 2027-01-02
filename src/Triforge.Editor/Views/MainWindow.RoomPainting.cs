using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal bool RoomCanvas => _room && Inline;
        private enum RoomTool { Walls, Carve, Floors, Pits, Rails, Erase, Furniture, Debris, Decor }
        private RoomTool _roomTool;
        private RoomPaint _plan, _basePlan, _pressPlan;
        private RoomPaint.Saved _range;
        private RoomShape _sourceRoom, _unpainted;
        private RoomCarving _carving;
        private Task _readingWalls;
        private RoomPaint.Frame _compiledFrame;
        private int _insertAt;
        private int _paintRoom, _paintLayer;
        private string _paintKey;
        private bool _roomErase;
        private readonly HashSet<int> _reserved = new();
        private readonly Stack<RoomPaint> _roomUndo = new(), _roomRedo = new();
        private int _floorId=0xc5;
        private RoomPiece _paintPiece;
        private int _skipped;
        internal bool RoomDirty => !_plan.Same(_basePlan);

        private void OpenRoomPaint()
        {
            _paintRoom=_w._open.Id;
            _paintLayer=Math.Max(0,_w._roomLayer);
            _paintKey=$"{_paintRoom}/{_paintLayer}";
            _sourceRoom=_w._ro.Get(_paintRoom);
            var layer=_sourceRoom.Objects[_paintLayer];
            if (_w._decor.RoomPaints.TryGetValue(_paintKey,out var previous))
            {
                if (previous.Matches(layer) && (previous.Frame==null ||
                    _paintLayer==0 && previous.Frame.Applied==_sourceRoom.LayoutByte)) _range=previous;
                else _count.Text="Pieces were changed by hand since. They stay where they are.";
            }
            _unpainted=_sourceRoom.Clone();
            _insertAt=_range?.Start??layer.Count;
            if(_range!=null)_unpainted.Objects[_paintLayer].RemoveRange(_range.Start,_range.Bytes.Length);
            if(_range?.Frame is {} frame)
            {
                _unpainted.Objects[0].RemoveRange(0,frame.Bytes.Length);
                _unpainted.LayoutByte=frame.Original;
                _insertAt-=frame.Bytes.Length;
            }
            _basePlan=_range?.Plan.Copy() ?? new RoomPaint();
            if(_range!=null)_basePlan.ReadLooks(layer.Skip(_range.Start).Take(_range.Bytes.Length));
            _basePlan.PitsHurt=_w._tables.PitsHurt(_paintRoom);
            _plan=_basePlan.Copy();
            // A new project room with no destination would otherwise drop Link into a missing room.
            if(_w._places.Room(_paintRoom) is { TravelHigh: [<0, ..] } &&
               _w._props.Header(_paintRoom)[9]==0 && !_sourceRoom.Objects.SelectMany(l=>l)
                   .Any(o=>RoomObjectBytes.Family(o)==1 && RoomObjectBytes.Id(o) is 0xa4 or 0xc3))
                _plan.PitsHurt=true;
            // Keep authored entrances, actor placements and interactive objects accessible.
            void Reserve(int x,int y,int width,int height)
            {
                for(int v=Math.Max(0,y);v<Math.Min(64,y+height);v++)
                for(int u=Math.Max(0,x);u<Math.Min(64,x+width);u++) _reserved.Add(v*64+u);
            }
            foreach(var item in _w._items)
            {
                if(item.Kind==RoomItemKind.Object)
                {
                    var o=_sourceRoom.Objects[item.Layer][item.Index];
                    if(!RoomTemplates.Kept(o) && RoomLook.KindOf(RoomObjectBytes.Family(o),RoomObjectBytes.Id(o))!=RoomLook.Kinds[3]) continue;
                }
                int margin=item.Kind==RoomItemKind.Door ? 5 : 0;
                Reserve(item.X/8-margin,item.Y/8-margin,item.W/8+2*margin,item.H/8+2*margin);
            }
            foreach(var e in _w._events.Where(e=>e.Source!=null)) Reserve(2*e.X,2*e.Y,2,2);
            Pending=_readingWalls=FindRoomWalls(_w._props.Header(_paintRoom)[2]);
            CanvasMap.CellPressed+=(p,right)=>
            {
                if(_w._preparingPaint || _dragging || _roomCompare.IsChecked==true)return;
                if(_carving==null && _roomTool==RoomTool.Carve && !right && !_readingWalls.IsCompleted)
                { _count.Text="Reading the room walls…"; return; }
                _pressPlan=_plan;
                _plan=_plan.Copy();
                _dragging=true;
                _roomErase=right || _roomTool==RoomTool.Erase;
                _anchor=_last=p;
                _skipped=0;
                RoomStroke(p);
            };
            CanvasMap.CellDragged+=p=>{if(_dragging)RoomStroke(p);};
            CanvasMap.CellReleased+=p=>
            {
                if(!_dragging)return;
                RoomStroke(p);
                _dragging=false;
                if(!_plan.Same(_pressPlan)) RememberRoomStroke(_pressPlan);
                _pressPlan=null;
                DrawRoomPreview();
            };
        }

        private async Task FindRoomWalls(int tileset)
        {
            try
            {
                _carving=await GameEngine.Run(()=>RoomCarving.Read(_unpainted,_paintLayer,tileset,_reserved));
                if(_count.Text=="Reading the room walls…")_count.Text="Drag across a wall to open it.";
            }
            catch(Exception ex) { _count.Text="Couldn’t read the original walls. "+ex.Message; }
        }

        private bool Reserved(int x,int y,int w,int h)
        {
            for(int v=y;v<y+h;v++)for(int u=x;u<x+w;u++)if(_reserved.Contains(v*64+u))return true;
            return false;
        }

        private void RememberRoomStroke(RoomPaint before)
        {
            _roomUndo.Push(before);
            _roomRedo.Clear();
        }

        internal void RoomHistory(bool back)
        {
            if(_dragging || _w._preparingPaint)return;
            var from=back?_roomUndo:_roomRedo;
            if(!from.TryPop(out var step))return;
            (back?_roomRedo:_roomUndo).Push(_plan);
            _plan=step;
            _pitReturn.IsChecked=step.PitsHurt;
            _skipped=0;
            DrawRoomPreview();
        }

        private RoomPaint RefreshedRoom()
        {
            var next=_plan.Copy();
            if(next.Rock.Count!=0)next.JoinedWalls=true;
            string Source(int family,int id)=>_roomLibrary.FirstOrDefault(p=>p.Family==family && p.Id==id)?.Look?.ToString();
            for(int i=0;i<next.Props.Count;i++)
                if(next.Props[i] is {Look:null} p && Source(p.Family,p.Id) is {} art)
                    next.Props[i]=p with {Look=art};
            foreach(var (key,id) in next.Ground)
                if(!next.FloorLooks.ContainsKey(key) && Source(1,id) is {} art)next.FloorLooks[key]=art;
            return next;
        }

        private void RefreshSavedRoom()
        {
            if(_dragging || _carving==null || _roomCompare.IsChecked==true)return;
            var next=RefreshedRoom();
            if(next.Same(_plan))return;
            RememberRoomStroke(_plan);
            _plan=next;
            DrawRoomPreview();
        }

        private void FillRock(bool solid)
        {
            if(_dragging)return;
            var saved=_plan;
            _plan=saved.Copy();
            _plan.Rock.Clear();
            if(!solid)_plan.Cuts.Clear();
            if(solid)
                for(int y=0;y<64;y+=8)for(int x=0;x<64;x+=8)
                    if(!Reserved(x,y,8,8))_plan.Rock.Add(RoomPaint.Block(x,y));
            if(!_plan.Same(saved))RememberRoomStroke(saved);
            _skipped=0;
            PickRoomTool(solid?RoomTool.Carve:RoomTool.Walls);
            DrawRoomPreview();
        }

        private int RoomUnit => _roomTool switch
        {
            RoomTool.Walls or RoomTool.Carve => 8,
            RoomTool.Floors or RoomTool.Pits => 4,
            _ => 1
        };
        private bool PropTool => _roomTool is RoomTool.Furniture or RoomTool.Debris or RoomTool.Decor;

        private void RoomStroke(PixelPoint p)
        {
            if(Shape.SelectedIndex!=0 || _roomTool==RoomTool.Rails && !_roomErase)
            {
                _plan=_pressPlan.Copy();
                _skipped=0;
            }
            if(_roomTool==RoomTool.Rails && !_roomErase)
            {
                RailTo(p);
            }
            else
            {
                int unit=RoomUnit;
                PixelPoint Cell(PixelPoint pt)=>new(pt.X/unit,pt.Y/unit);
                void Touch(int x,int y)
                {
                    if((uint)(x*unit)>=64 || (uint)(y*unit)>=64)return;
                    TouchRoom(x*unit,y*unit);
                }
                if(Shape.SelectedIndex==0)
                {
                    int width=PropTool?1:(int)_size.Value;
                    var prev=Cell(_last);
                    foreach(var q in LineCells(prev,Cell(p)))
                    {
                        // Do not leave two carved corridor sections connected only at a corner.
                        if(unit==8 && prev.X!=q.X && prev.Y!=q.Y)Touch(q.X,prev.Y);
                        for(int j=0;j<width;j++)for(int i=0;i<width;i++)
                            Touch(q.X-width/2+i,q.Y-width/2+j);
                        prev=q;
                    }
                }
                else
                {
                    var rect=Span(Cell(_anchor),Cell(p));
                    for(int y=rect.Y;y<rect.Bottom;y++)
                    for(int x=rect.X;x<rect.Right;x++)
                        if(Shape.SelectedIndex==1 || InEllipse(rect,x,y))Touch(x,y);
                }
            }
            _last=p;
            DrawRoomPreview();
        }

        private void TouchRoom(int x,int y)
        {
            int block=RoomPaint.Block(x,y), patch=RoomPaint.Patch(x,y);
            if(_roomTool is RoomTool.Walls or RoomTool.Carve)
            {
                // A restoring drag usually starts and ends on ordinary floor. Don't build rock there.
                if(_roomTool==RoomTool.Carve && _roomErase && _pressPlan.Cuts.Count!=0)
                {
                    foreach(int p in RoomCarving.Sections(x,y))_plan.Cuts.Remove(p);
                }
                else if((_roomTool==RoomTool.Walls) != _roomErase)
                {
                    if(Reserved(x,y,8,8)) { _skipped++; return; }
                    _plan.Rock.Add(block);
                }
                else
                {
                    _plan.Rock.Remove(block);
                    if(_roomTool==RoomTool.Carve)_skipped+=_carving?.Cut(_plan,x,y)??0;
                }
                return;
            }
            if(_roomErase)
            {
                if(_roomTool==RoomTool.Erase)
                {
                    _plan.Rock.Remove(block);
                    _plan.Cuts.Remove(patch);
                }
                if(_roomTool is RoomTool.Floors or RoomTool.Pits or RoomTool.Erase)
                {
                    _plan.Ground.Remove(patch);
                    _plan.FloorLooks.Remove(patch);
                }
                if(_roomTool is RoomTool.Rails or RoomTool.Erase)
                {
                    _plan.EraseRail(x,y);
                }
                if(PropTool || _roomTool==RoomTool.Erase)_plan.Props.RemoveAll(d=>d.Covers(x,y));
                return;
            }
            if(_roomTool is RoomTool.Floors or RoomTool.Pits)
            {
                if(x<8 || y<8 || x>=56 || y>=56 || Reserved(x,y,4,4) || _plan.Solid(x,y)) { _skipped++; return; }
                _plan.Ground[patch]=_roomTool==RoomTool.Pits?0xa4:_floorId;
                if(_roomTool==RoomTool.Floors && _roomLibrary.FirstOrDefault(p=>p.Family==1 && p.Id==_floorId)?.Look is {} look)
                    _plan.FloorLooks[patch]=look.ToString();
                else _plan.FloorLooks.Remove(patch);
                return;
            }
            if(_paintPiece is not { } piece)return;
            int w=piece.W,h=piece.H;
            if(x<6 || y<8 || x+w>58 || y+h>58 || x-piece.X0<0 || x-piece.X0>RoomObjectBytes.MaxX(piece.Family)
                || y-piece.Y0<0 || y-piece.Y0>63 || Reserved(x,y,w,h)) { _skipped++;return; }
            if(_plan.Props.Any(a=>x<a.X+a.W && y<a.Y+a.H && x+w>a.X && y+h>a.Y))return;
            for(int v=y;v<y+h;v++)for(int u=x;u<x+w;u++)
                if(_plan.Solid(u,v)||_plan.Pit(u,v)) { _skipped++; return; }
            _plan.Props.Add(new(piece.Family,piece.Id,piece.Sx,piece.Sy,x,y,w,h,piece.X0,piece.Y0,piece.Look?.ToString()));
        }

        private void RailTo(PixelPoint end)
        {
            void Run(bool vertical,int line,int a,int b)
            {
                int start=Math.Min(a,b),last=Math.Max(a,b);
                if(last-start<3) { start=Math.Min(start,54); last=start+3; }
                if(line<(vertical?6:8) || line>=58 || start<(vertical?8:6) || last>=58){_skipped++;return;}
                for(int i=start;i<=last;i++)
                {
                    int x=vertical?line:i,y=vertical?i:line;
                    if(_reserved.Contains(y*64+x) || _plan.Solid(x,y)) { _skipped++;return; }
                }
                for(int i=start;i<=last;i++) (vertical?_plan.Down:_plan.Across).Add(vertical?i*64+line:line*64+i);
            }
            if(Shape.SelectedIndex==1 && Math.Abs(end.X-_anchor.X)>=3 && Math.Abs(end.Y-_anchor.Y)>=3)
            {
                Run(false,_anchor.Y,_anchor.X,end.X);
                Run(false,end.Y,_anchor.X,end.X);
                Run(true,_anchor.X,_anchor.Y,end.Y);
                Run(true,end.X,_anchor.Y,end.Y);
            }
            else if(Math.Abs(end.X-_anchor.X)>=Math.Abs(end.Y-_anchor.Y)) Run(false,_anchor.Y,_anchor.X,end.X);
            else Run(true,_anchor.X,_anchor.Y,end.Y);
        }

        private MapPicture _lastPreview;
        private void DrawRoomPreview()
        {
            _paintValid=false;
            ApplyButton.IsEnabled=false;
            _undoPaint.IsEnabled=_roomUndo.Count>0 && !_dragging;
            _redoPaint.IsEnabled=_roomRedo.Count>0 && !_dragging;
            _roomCompare.IsEnabled=RoomDirty;
            if(_roomCompare.IsChecked==true)_roomCompare.IsChecked=false;
            if(!_dragging) Pending=RenderRoomDraft(++_generation);
            else if(!_frameQueued) Pending=QueueRoomFrame();
        }

        // Coalesce moves, but keep showing new frames during a continuous drag.
        private async Task QueueRoomFrame()
        {
            _frameQueued=true;
            await Task.Delay(30);
            if(_dragging && _w.Shapes==this)
            {
                int gen=++_generation;
                await RenderRoomDraft(gen);
                _frameQueued=false;
                if(_dragging && _w.Shapes==this && gen==_generation && !_plan.Same(_lastFrame))
                    Pending=QueueRoomFrame();
            }
            else _frameQueued=false;
        }

        private RoomPaint _lastFrame;
        private List<RoomObject> _compiled;
        private async Task RenderRoomDraft(int gen)
        {
            try
            {
                await _readingWalls;
                if(gen!=_generation)return;
                if(_dragging)_lastFrame=_plan.Copy();
                if(!RoomDirty)
                {
                    ShowRoomFrame();
                    _count.Text=_skipped>0?"Keep clear of edges, doors and occupied tiles.":
                        _roomTool==RoomTool.Carve?"Drag across a wall to open it.":"No pending changes.";
                    return;
                }
                if(_carving!=null)
                {
                    _plan.Rim=_carving.FinishEdges(_plan);
                    _plan.JoinedWalls=_plan.Rock.Count!=0;
                }
                var parts=_plan.Compile();
                var frame=_paintLayer==0?RoomCarving.Join(_unpainted,_plan,_w._file):null;
                if(parts.Count+(frame?.Bytes.Length??0)>256) { _count.Text="Over 256 pieces. Undo a stroke or erase some details."; return; }
                var shape=_unpainted.Clone();
                shape.Objects[_paintLayer].InsertRange(_insertAt,parts);
                if(frame!=null)
                {
                    shape.Objects[0].InsertRange(0,frame.Objects);
                    shape.LayoutByte=frame.Applied;
                }
                var header=_w._props.Header(_paintRoom);
                string full=await GameEngine.RoomTablesFull(_paintRoom,header,shape);
                if(gen!=_generation)return;
                if(full!=null) { _count.Text=full;return; }
                var rendered=await GameEngine.Room(_paintRoom,header,shape);
                if(gen!=_generation)return;
                if(!rendered.ByTheGame){_count.Text="This room could not be drawn. Undo the last stroke.";return;}
                _compiled=parts;
                _compiledFrame=frame;
                _paintValid=true;
                _lastPreview=rendered;
                ShowRoomFrame();
                _count.Text=(frame!=null?"Camera follows the opening":$"{parts.Count} painted pieces")+
                    (_skipped>0?" · Skipped protected tiles":" · Preview");
                ApplyButton.IsEnabled=!_dragging && _roomCompare.IsChecked!=true;
            }
            catch(Exception ex) { if(gen==_generation)_count.Text=ex.Message; }
        }

        internal async Task<bool> ApplyRoomPaint()
        {
            if(!RoomDirty || _compiled==null || Drawing || !ApplyButton.IsEnabled)return false;
            await _w._gate.WaitAsync();
            try
            {
                if(_w.Shapes!=this || !_w.InRoomObjects || _w._open.Id!=_paintRoom || _w._layerHidden[_paintLayer] ||
                    _w._layerLocked[_paintLayer] || !_sourceRoom.SameAs(_w._ro.Get(_paintRoom)))
                { _count.Text="The room or the layer changed. Cancel and choose Walls & floors again."; return false; }
                int start=_insertAt+(_compiledFrame?.Bytes.Length??0);
                bool committed=false;
                bool changePits=_plan.HasPits && _plan.PitsHurt!=_w._tables.PitsHurt(_paintRoom);
                await _w.RoomChangeNow(work=>
                {
                    var layer=work.Layers[_paintLayer];
                    if(_range!=null)layer.RemoveRange(_range.Start,_range.Bytes.Length);
                    if(_range?.Frame is {} oldFrame)layer.RemoveRange(0,oldFrame.Bytes.Length);
                    layer.InsertRange(_insertAt,_compiled.Select(o=>new Ent{O=o}));
                    if(_compiledFrame!=null)layer.InsertRange(0,_compiledFrame.Objects.Select(o=>new Ent{O=o}));
                    work.Shape.LayoutByte=_compiledFrame?.Applied??_unpainted.LayoutByte;
                    return true;
                },"Draw walls and floors",alsoDo:()=>
                {
                    if(changePits)_w._tables.SetPitsHurt(_paintRoom,_plan.PitsHurt);
                    if(_compiled.Count==0)_w._decor.RoomPaints.Remove(_paintKey);
                    else _w._decor.RoomPaints[_paintKey]=new(start,_compiled.Select(RoomPaint.Pack).ToArray(),_plan.Copy(),_compiledFrame);
                    committed=true;
                },includeBrushes:true,includeTables:changePits);
                if(!committed)_count.Text=_w._state.Text;
                else _w._state.Text="Room applied. Ctrl+Z undoes this edit. Ctrl+S saves the project.";
                return committed;
            }
            finally { _w._gate.Release(); }
        }
    }
}
