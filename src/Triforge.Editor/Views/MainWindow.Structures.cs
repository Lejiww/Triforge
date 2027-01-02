using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Controls;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private static bool CanChangeRoof(int kind, int finish) => kind < 2 && finish is not (1 or 2);

    internal sealed partial class ShapeWindow
    {
        private bool Building=>Style=="Structures";
        internal readonly ComboBox HouseTool=Options(["Village house","Shop","Castle","Temple","Village block","Change height","Remove building","Change finish","Woodland hut","Add interiors","Open interior","Add villagers","Change roof",..PieceNames]);
        internal readonly CheckBox People=new(){Content="Add villagers and shops",IsChecked=false};
        private void ResidentOption()
        {
            MakeHomes.Content="With rooms inside";
            ToolTip.SetTip(MakeHomes,"Makes the rooms inside and joins them to the doors. Without this, Link cannot go in.");
            People.IsEnabled=MakeHomes.IsChecked==true || !Village && HouseTool.SelectedIndex==9;
            ToolTip.SetTip(People,"Add people at home and outside, plus two items for sale per shop. Requires interiors.");
        }
        internal int VisitRoom;
        internal readonly CheckBox MakeHomes=new(){Content="With rooms inside",IsChecked=false};
        internal readonly List<InteriorLot> HomeLots=new();
        internal readonly ComboBox FinishChoice=Options(StructureStyleNames.Select(n=>"Finish · "+n).Append("Finish · local mix").ToArray());
        internal readonly ComboBox Storeys=Options("1 storey","2 storeys","3 storeys");
        internal readonly ComboBox RoofChoice=Options("Roof · local mix","Roof · red","Roof · blue","Roof · timber");
        internal readonly ComboBox EntryChoice=Options("Entrance · centre","Entrance · left","Entrance · right");
        internal readonly CheckBox ResizeFootprint=new(){Content="Resize footprint",IsChecked=false};
        private const int ResizeKind=-3;
        internal readonly CheckBox ClearSite=new(){Name="ClearBrushObstructions",Content="Clear obstructions",IsChecked=false};
        private StackPanel _townPanel;
        private string _structureStatus;
        private readonly List<Lot> _plots=new();
        private readonly Stack<Lot[]> _townUndo=new();
        private sealed record Lot(int Kind,int Floors,int Roof,int Door,int Finish,HashSet<PixelPoint> Area,string Key);
        private sealed record House(int X,int Front,int Width,int Depth,int Kind,int Floors,int Roof,int Door,string Id,int Finish)
        {
            internal int Top=>Front-Depth-2*(Floors-1);
            internal int Entry=>Door switch {1=>2,2=>Width-4,_=>(Width-2)/2};
            internal bool Step(int x)=>x>=X+Entry && x<X+Entry+2;
            internal IEnumerable<PixelPoint> Cells()
            {
                for(int y=Top;y<Front;y++)for(int x=X;x<X+Width;x++)yield return new(x,y);
                yield return new(X+Entry,Front);yield return new(X+Entry+1,Front);
            }
        }

        private StackPanel StructureTools()
        {
            HouseTool.SelectionChanged+=(_,_)=>{
                if(HouseTool.SelectedIndex>=13){_size.Value=IsWallNetwork(HouseTool.SelectedIndex)?5:1;Shape.SelectedIndex=(HouseTool.SelectedIndex is 15 or 16 or 17 or 21 || IsRegionalArea(HouseTool.SelectedIndex) || IsSmartPiece(HouseTool.SelectedIndex))?1:0;}
                Settings();
            };
            FinishChoice.SelectionChanged+=(_,_)=>Settings();
            ResizeFootprint.IsCheckedChanged+=(_,_)=>Settings();
            ClearSite.IsCheckedChanged+=(_,_)=>{KeepGround.IsEnabled=ClearSite.IsChecked==true;Refresh();};
            ToolTip.SetTip(ClearSite,"Clear complete scenery footprints to make room for the brush. Actors, starts, linked buildings and crossings stay protected.");
            MakeHomes.IsCheckedChanged+=(_,_)=>{ResidentOption();if(Building)Refresh();};
            People.IsCheckedChanged+=(_,_)=>{if(Building)Refresh();};
            ToolTip.SetTip(MakeHomes,"Make a furnished room per floor, linked stairs, and a return to each doorstep.");
            ToolTip.SetTip(Dedication,"Decor and atmosphere for newly furnished temples. No hostiles or traps.");
            Dedication.MaxDropDownHeight=300;
            return _townPanel=new StackPanel {Spacing=6,Children={HouseTool,ResizeFootprint,Storeys,FinishChoice,RoofChoice,EntryChoice,MakeHomes,Dedication,People,HomeControls()}};
        }
        private void StructureSettings()
        {
            if(_townPanel==null)return;
            _townPanel.IsVisible=Building;
            if(!Building)return;
            int k=HouseTool.SelectedIndex;
            ResizeFootprint.IsVisible=BuildWorkspace && k==5;
            ShowHomeControls();
            Dedication.IsVisible=k==3;
            Storeys.IsVisible=k is not (6 or 7 or 9 or 10 or 11 or 12) && !(k==5 && ResizeFootprint.IsChecked==true);
            ClearSite.IsVisible=k is not (6 or 7 or 9 or 10 or 11 or 12);
            MakeHomes.IsVisible=k is 0 or 1 or 2 or 3 or 4 or 8;
            People.IsVisible=MakeHomes.IsVisible || k==9;
            ResidentOption();
            FinishChoice.IsVisible=k is not (5 or 6 or 8 or 9 or 10 or 11 or 12);
            RoofChoice.IsVisible=k==12 || k is 0 or 1 or 4 && FinishChoice.SelectedIndex is not (1 or 2);
            EntryChoice.IsVisible=k is 0 or 1 or 8;
            if(k>=13)Storeys.IsVisible=ClearSite.IsVisible=FinishChoice.IsVisible=false;
            if(IsWallNetwork(k)){_dimensions.IsVisible=_size.IsVisible=true;_dimensions.Text=$"Wall width: {(int)_size.Value} tiles";}
            _density.IsVisible=_amount.IsVisible=_shuffle.IsVisible=_protect.IsVisible=false;
            _note.Text=k switch {
                25=>"Place the two walkable doorstep tiles just below a door.",
                18=>"Place a two-tile door below a roof to fit its eaves. Doors are decorative.",
                22=>"Place the village arch over a path. Allow six tiles across and two high. The centre stays open.",
                >=26 when RegionPart(k) is { } r=>IsSmartPiece(k)?SmartHint(r):r.Mode=="wallnet"?"Draw a castle wall; [ and ] set its width. Rectangle draws a wall all round; right-drag through it to make a gate.":r.Mode=="path" || r.Mode=="fill"?"Draw ground to walk on. Right-drag erases.":r.Mode=="strip"?"Drag a line or rectangle to repeat this section; right-drag lifts complete pieces.":"Click to stamp a complete native-art section. Drag to repeat; right-drag removes the entire footprint.",
                >=13=>"Click or drag to build. Right-drag removes pieces. Open arches and paving are walkable. Doors are decorative.",
                4=>"Draw a neighbourhood. Houses and shops face clear lanes. Height sets the tallest house.",
                5=>ResizeFootprint.IsChecked==true?"Drag a new width and depth over one building. Its doorstep and linked room stay put.":"Pick a height, then touch a building. Its entrance and footprint stay in place.",
                6=>"Touch a building to remove it and reveal its original ground.",
                7=>"Choose a finish, then draw over buildings to restyle them in place.",
                8=>"Click for a woodland hut or drag for a wider lodge. Extra floors grow above the door.",
                9=>"Draw over existing buildings to furnish and connect any that lack interiors.",
                10=>"Click a linked building to edit its ground floor. Apply any new buildings first.",
                12=>"Brush houses and shops to change just their roofs. Timber-only finishes keep their roofs.",
                11=>"Draw over buildings to add residents and stock shops. Creates missing interiors and leaves existing residents alone.",
                2=>"Click for a keep or drag a 12 × 7 lot or larger. Towers and a gate fit the span.",
                3=>"Click for a shrine or drag an 8 × 6 lot or larger. The aisles grow with the temple.",
                _=>"Click for a standard building or drag to size it. Extra floors grow upwards from the same foundation."};
            _help.Text=k>=13?"Right-drag removes a complete door, pillar or gate.":k==6?"Removing a building unlinks its door. Its rooms are kept in the map tree.":
                k==10?"Use the floor buttons in the room to visit the other storeys or go outside.":
                "Step onto a doorstep in Test play. To edit a building later, choose Open interior.";
        }
        private string _lotId;
        private void CommitStructure(bool record=true)
        {
            if(_mask.Count==0)return;
            if(HouseTool.SelectedIndex==10)
            {
                _mask.Clear();
                if(_plots.Count!=0){_note.Text="Apply or clear this preview first.";return;}
                if(_known==null)FindProps();
                int id=_known.GetValueOrDefault(_anchor)?.Design?.Home??0;
                if(id==0 || !_w._ro.Has(id)){_note.Text="No linked room here. Use Add interiors on a completed building.";return;}
                VisitRoom=id;
                if(!Inline)Close();return;
            }
            if(record)_townUndo.Push(_plots.ToArray());
            var stroke=new HashSet<PixelPoint>(_mask);
            if(!_regionErase && IsWallNetwork(HouseTool.SelectedIndex) && Shape.SelectedIndex==1)
                stroke=CastleWallRing(stroke,(int)_size.Value);
            _plots.Add(new(_regionErase?(HouseTool.SelectedIndex>=13?ErasePiece:6):BuildWorkspace && HouseTool.SelectedIndex==5 && ResizeFootprint.IsChecked==true?ResizeKind:HouseTool.SelectedIndex,Storeys.SelectedIndex+1,
                RoofChoice.SelectedIndex,EntryChoice.SelectedIndex,FinishChoice.SelectedIndex,stroke,_lotId??Guid.NewGuid().ToString("N")));
            _mask.Clear();
        }
        private void ClearStructures()
        {
            if(_plots.Count>0){_townUndo.Push(_plots.ToArray());_plots.Clear();}
            Refresh();
        }
        private void UndoStructure()
        {
            if(!_townUndo.TryPop(out var before))return;
            _plots.Clear();_plots.AddRange(before);Refresh();
        }

        // Largest inscribed rectangle of an ellipse or freehand stroke.
        // Use the skyline of each row so a concave brush never fills a notch.
        private static PixelRect LotBounds(HashSet<PixelPoint> cells,bool fitted)
        {
            int left=cells.Min(p=>p.X),right=cells.Max(p=>p.X),top=cells.Min(p=>p.Y),bottom=cells.Max(p=>p.Y);
            int width=right-left+1,height=bottom-top+1;
            if(!fitted || width*height==cells.Count)return new(left,top,width,height);
            var columns=new int[width+1];var stack=new Stack<int>();var best=new PixelRect();
            for(int y=top;y<=bottom;y++)
            {
                stack.Clear();
                for(int i=0;i<=width;i++)
                {
                    columns[i]=i<width && cells.Contains(new(i+left,y))?columns[i]+1:0;
                    while(stack.Count>0 && columns[stack.Peek()]>columns[i])
                    {
                        int n=columns[stack.Pop()],start=stack.Count==0?0:stack.Peek()+1;
                        if((i-start)*n>best.Width*best.Height)best=new(left+start,y-n+1,i-start,n);
                    }
                    stack.Push(i);
                }
            }
            return best;
        }

        private bool _lotWarning;
        private void ClearLotWarning()
        {
            if(!_lotWarning)return;
            _lotWarning=false;
            var old=CanvasMap.Overlay;
            CanvasMap.Overlay=null;
            (old as IDisposable)?.Dispose();
            _count.ClearValue(TextBlock.ForegroundProperty);
        }

        private void ShowLotWarning(IEnumerable<PixelPoint> footprint,PixelPoint? obstruction)
        {
            var mask=new Picture(_width,_height);
            foreach(var p in footprint)
            {
                if((uint)p.X>=_width || (uint)p.Y>=_height)continue;
                int at=(p.Y*_width+p.X)*4;
                mask.Bgra[at]=36;mask.Bgra[at+1]=44;mask.Bgra[at+2]=245;
                mask.Bgra[at+3]=(byte)(p==obstruction?236:110);
            }
            CanvasMap.Overlay=Bitmaps.From(mask);
            _count.Foreground=Ui.Bad;
            _lotWarning=true;
        }

        private void PlanStructures()
        {
            HomeLots.Clear();
            var connect=new HashSet<string>();
            var populate=new HashSet<string>();
            if(_propsOnMap==null)FindProps();
            var map=_w.Painted;var upper=_w.UpperOf(_w.OpenKey);
            var saved=_known.Where(k=>k.Value.Design!=null && k.Value.Stamp!=null)
                .GroupBy(k=>k.Value.Stamp).ToDictionary(g=>g.Key,g=>g.ToDictionary(k=>k.Key,k=>k.Value));
            var present=new Dictionary<string,House>();
            var old=new Dictionary<string,House>();
            var blocked=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            ReserveCrossings(blocked);
            if(_w._project.Start is {Room:null} start && start.Map==_w._open.Id)blocked.Add(new(start.X,start.Y));
            foreach(var (key,parts) in saved)
            {
                var m=parts.Values.First();var a=m.Design;
                int left=parts.Keys.Min(p=>p.X),width=parts.Keys.Max(p=>p.X)-left+1;
                var info=new House(left,m.Foot,width,a.Depth,a.Kind,a.Floors,a.Roof,a.Door,key,a.Finish);
                if(a.Kind is <0 or >3 || width<(a.Kind==2?12:a.Kind==3?8:NightField && a.Door==0?4:6) || a.Depth<(a.Kind==2?7:a.Kind==3?6:4) ||
                   a.Depth>_height || a.Floors is <1 or >3 || m.Foot>=_height || info.Top<0 ||
                   !info.Cells().ToHashSet().SetEquals(parts.Keys) || parts.Any(t=>upper[t.Key.Y,t.Key.X]!=t.Value.Crown))
                {blocked.UnionWith(parts.Keys);continue;}
                old[key]=present[key]=info;
            }
            var occupied=new HashSet<PixelPoint>();
            IEnumerable<PixelPoint> Reserve(House h)=>h.Cells().Concat(new[]{
                new PixelPoint(h.X+h.Entry,h.Front+1),new PixelPoint(h.X+h.Entry+1,h.Front+1)});
            foreach(var h in present.Values)occupied.UnionWith(Reserve(h));
            var sites=new Dictionary<string,SiteWork>();
            var natural=SiteObjects(upper);
            DecorBook.Mark Ground(PixelPoint p)
            {
                var m=_known.GetValueOrDefault(p);
                if(m?.Design==null)return m??new(map[p.Y,p.X],0);
                return m with {Tile=m.Under,Foot=0,Terrain=m.Design.Ground,Stamp=null,Under=-1,Crown=-1,Design=null};
            }
            string reason=null;
            PixelPoint? obstruction=null;
            bool Reject(string message){reason=message;return false;}
            bool Place(House h)
            {
                reason=null;
                obstruction=null;
                if(h.X<0 || h.X+h.Width>_width || h.Top<0 || h.Front+1>=_height)
                    return Reject($"Move inward. Allow {h.Width} × {h.Front-h.Top} tiles plus two rows for the entrance.");
                var site=new SiteWork();
                int rise=Ground(new(h.X,h.Front-1)).Rise;
                foreach(var p in Reserve(h))
                {
                    obstruction=p;
                    bool retainedDoor=old.TryGetValue(h.Id,out var prior) && p.Y>=prior.Front && prior.Step(p.X);
                    if(occupied.Contains(p) || blocked.Contains(p) && !retainedDoor)return Reject("Blocked by a building, event, crossing or start point.");
                    var m=Ground(p);
                    if(m.Rise!=rise || m.Ramp && !m.Trail)return Reject("Choose flat ground away from slopes.");
                    if(m.Surface>0 || m.Crossing!=null || m.Cascade!=null)return Reject("Move away from water, cliffs and crossings.");
                    bool replacing=_known.GetValueOrDefault(p)?.Design!=null;
                    if(ClearSite.IsChecked==true && !replacing)
                    {
                        if(!PrepareSite(p,site,natural,upper,blocked,p.Y==h.Front+1,replaceBrush:true))return Reject("A protected object or terrain feature occupies the site.");
                        ClearToPlainGround(site);
                        m=site.Floors.GetValueOrDefault(p,m);
                    }
                    if(m.Stamp!=null)return false;
                    int above=replacing?-1:site.Tops.GetValueOrDefault(p,upper[p.Y,p.X]);
                    // Hill trails also carry the ramp flag. The approach is
                    // reserved for walking only and is never painted over.
                    if(p.Y==h.Front+1 && (m.Terrain=="auto:path" || m.Trail) && m.Plant==0 && (above<0 || above==m.Detail))continue;
                    if(m.Ramp)return false;
                    if(m.Terrain is not (null or "wild:soil" or "auto:hill") || m.Detail>=0 || m.Crown>=0 ||
                        above>=0 ||
                        m.Terrain==null && !OpenSoil(m.Tile) || GroundPixels(m.Tile)==null)return false;
                }
                sites[h.Id]=site;present[h.Id]=h;occupied.UnionWith(Reserve(h));return true;
            }
            int missed=0;
            if(Village)
                PlanVillage(blocked,occupied,upper,natural,present,sites,Place,Reserve);
            else foreach(var b in _plots)
            {
                if(b.Kind>=13)continue;
                int kind=b.Kind==8?0:b.Kind;missed=0;
                int Finish(int k,int x,int y)
                {
                    if(b.Kind==8)return BuildWorkspace?0:2;
                    if(b.Finish!=9)return b.Finish;
                    int pick=Fleck(x,y,81)%4;
                    return k switch {1=>pick==0?3:4,2=>pick==0?6:pick==1?5:8,3=>pick==0?6:pick==1?5:7,_=>pick};
                }
                if(kind is ResizeKind or 5 or 6 or 7 or 9 or 11 or 12)
                {
                    var touched=present.Values.Where(h=>h.Cells().Any(b.Area.Contains)).ToArray();
                    if(kind==ResizeKind && touched.Length!=1){missed++;continue;}
                    foreach(var h in touched)
                    {
                        if(kind is 9 or 11){connect.Add(h.Id);if(kind==11)populate.Add(h.Id);continue;}
                        if(kind==12)
                        {
                            if(CanChangeRoof(h.Kind, h.Finish))
                                present[h.Id]=h with{Roof=b.Roof>0?b.Roof:1+Fleck(h.X,h.Front,19)%3};
                            continue;
                        }
                        present.Remove(h.Id);occupied.ExceptWith(Reserve(h));
                        if(kind==6)continue;
                        var replacement=kind==7?h with {Finish=Finish(h.Kind,h.X,h.Front)}:h with {Floors=b.Floors};
                        if(kind==ResizeKind)
                        {
                            var rect=LotBounds(b.Area,true);
                            int minWidth=h.Kind==2?12:h.Kind==3?8:6,minDepth=h.Kind==2?7:h.Kind==3?6:4;
                            replacement=h with {Width=Math.Max(minWidth,rect.Width),Depth=Math.Max(minDepth,rect.Height)};
                            replacement=replacement with {X=h.X+h.Entry-replacement.Entry};
                        }
                        if(!Place(replacement))
                        {present[h.Id]=h;occupied.UnionWith(Reserve(h));missed++;}
                    }
                    if(touched.Length==0)missed++;
                    continue;
                }
                var r=LotBounds(b.Area,kind!=4);
                int Roof(int x,int y)=>b.Kind==8?3:b.Roof>0?b.Roof:1+Fleck(x,y,19)%3;
                if(kind==4)
                {
                    int cols=Math.Max(1,r.Width/9),rows=Math.Max(1,r.Height/(7+(b.Floors-1)*2));
                    int n=0;
                    for(int j=0;j<rows;j++)for(int i=0;i<cols;i++)
                    {
                        int x0=r.X+r.Width*i/cols,x1=r.X+r.Width*(i+1)/cols;
                        int y0=r.Y+r.Height*j/rows,y1=r.Y+r.Height*(j+1)/rows;
                        int v=Fleck(x0,y0,6),floors=1+v%b.Floors;bool added=false;
                        for(int attempt=0;attempt<6 && !added;attempt++)
                        {
                            int height=attempt<3?floors:1;
                            int width=attempt==0 && x1-x0>=10 && v%2==0?8:6;
                            int depth=Math.Min(4+v%2,y1-y0-2-2*(height-1));
                            if(depth<4)continue;
                            int x=x0+(x1-x0-width)/2+(attempt%3==1?1:attempt%3==2?-1:0);
                            int front=y1-2;
                            int building=n%4==1?1:0;
                            var h=new House(x,front,width,depth,building,height,Roof(x,front),0,b.Key+"-"+n,Finish(building,x,front));
                            if(x<x0 || x+width>x1 || !h.Cells().All(b.Area.Contains))continue;
                            added=Place(h);
                        }
                        if(!added)missed++;
                        n++;
                    }
                }
                else
                {
                    int w=kind==2?12:kind==3?8:6,d=kind==2?7:kind==3?6:4;
                    if(BuildWorkspace && b.Area.Count==1)d=NativePrefabDepth(kind,b.Kind==8?3:Roof(r.X,r.Y));
                    int span=Math.Max(r.Width,w),depth=Math.Max(r.Height,d);
                    bool click=b.Area.Count==1;
                    int left=click?r.X-w/2:r.X;
                    int front=click?r.Y:r.Y+depth;
                    var h=new House(left,front,span,depth,kind,b.Floors,Roof(left,front),kind>=2?0:b.Door,b.Key,Finish(kind,left,front));
                    if(!Place(h))
                    {
                        missed++;
                        if(Inline && b==_plots[^1])ShowLotWarning(Reserve(h),obstruction);
                    }
                }
            }
            // Only final, accepted buildings spend their clearing work. A
            // rejected stroke or a cancelled draft cannot leave a bald spot.
            foreach(var (id,site) in sites)
            {
                if(!present.ContainsKey(id))continue;
                foreach(var (p,m) in site.Floors)Output[p]=m;
                foreach(var (p,t) in site.Tops)Canopy[p]=t;
            }
            int cleared=Output.Keys.Union(Canopy.Keys).Count();
            int changes=0;
            // (rooms deleted since: the building has none any more, and may be given new ones)
            int Home(string id)=>saved.TryGetValue(id,out var group) && group.Values.First().Design.Home is var home && _w._ro.Has(home)?home:0;
            InteriorLot LotFor(House h,int floors)=>new(h.Id,h.X+h.Entry,h.Front,h.Kind,floors,h.Finish,Home(h.Id));
            foreach(var (key,h) in old)
            {
                if(present.GetValueOrDefault(key)==h)continue;
                foreach(var p in saved[key].Keys){Output[p]=Ground(p);Canopy[p]=-1;}
                if(!present.ContainsKey(key)){changes++;if(Home(key)>0)HomeLots.Add(LotFor(h,0));}
            }
            foreach(var h in present.Values)
            {
                var prior=old.GetValueOrDefault(h.Id);
                bool create=Home(h.Id)==0 && (connect.Contains(h.Id) || prior==null && MakeHomes.IsChecked==true);
                bool residents=create && People.IsChecked==true || populate.Contains(h.Id);
                if(residents && !create && Home(h.Id)>0 && _w._book.Events.Any(e=>
                    e.Map==Triforge.Api.EventBook.MapKey(true,Home(h.Id)) && NpcRole(e)!=null))residents=false;
                if(prior==h && !create && !residents)continue;
                if(create || residents || Home(h.Id)>0 && prior?.Floors!=h.Floors)
                    HomeLots.Add(LotFor(h,h.Floors) with {Populate=residents,OnlyPeople=residents && prior==h && !create});
                if(prior==h && !create){changes++;continue;}
                changes++;
                var art=h.Kind<2 && h.Finish is 1 or 2?h with {Roof=3}:h;
                // Narrow houses use the normal corners, both door panels
                // and an uninterrupted roof. Omit only the two window bays.
                if(h.Width==4)art=art with {Width=6};
                var pixels=BuildWorkspace?DrawPrefab(art):DrawBuilding(art);
                DressStructure(pixels,art,h.Finish);
                if(h.Width==4)
                {
                    uint[] narrow=new uint[pixels.Length/6*4];
                    for(int i=0;i<narrow.Length;i+=64)
                    {
                        int src=i/64*96;
                        Array.Copy(pixels,src,narrow,i,16);
                        Array.Copy(pixels,src+32,narrow,i+16,32);
                        Array.Copy(pixels,src+80,narrow,i+48,16);
                    }
                    pixels=narrow;
                }
                if(NightField)NightStone(pixels,h.Front+h.X);
                foreach(var p in h.Cells())
                {
                    var m=Output.GetValueOrDefault(p)??Ground(p);
                    var panel=new uint[256];
                    for(int j=0;j<16;j++)Array.Copy(pixels,((p.Y-h.Top)*16+j)*h.Width*16+(p.X-h.X)*16,panel,16*j,16);
                    if(Village && p.Y==h.Front)DressVillageStep(h,p,panel,m.Tile);
                    int top=Canopy[p]=Variant(panel);
                    // Only the foundation blocks movement. The upper floor and
                    // first roof row can overlap a walker behind the building.
                    bool solid=p.Y>h.Front-h.Depth && p.Y<h.Front;
                    int baseTile=solid?Variant(GroundPixels(m.Tile),1):m.Tile;
                    Output[p]=m with {Tile=baseTile,Under=m.Tile,Crown=top,Foot=h.Front,Stamp=h.Id,Terrain="structure",
                        Design=new(h.Kind,h.Floors,h.Roof,h.Door,h.Depth,m.Terrain,h.Finish,Home(h.Id))};
                }
            }
            if(Village){PaintVillageRoads(blocked,occupied);return;}
            _structureStatus=changes==0?"No buildings changed.":$"{changes} building{(changes==1?"":"s")}  ·  one undo step";
            if(cleared>0)_structureStatus+=$"\nClears {cleared} tile{(cleared==1?"":"s")} of scenery.";
            int inside=HomeLots.Sum(h=>h.Floors);
            if(inside>0)_structureStatus+=$"\n{inside} linked interior floor{(inside==1?"":"s")}";
            if(_lotWarning)
                _structureStatus=(reason??(ClearSite.IsChecked==true?"Choose open ground with a clear doorway.":"Enable Clear site to replace scenery."))+
                    (changes>0?" Earlier buildings can still be applied.":"");
            else if(missed>0)_structureStatus+=ClearSite.IsChecked!=true
                ?"\nTurn on Clear site to replace trees, bushes and rocks."
                :_plots.LastOrDefault()?.Kind==4
                    ?$"\nSkipped {missed} blocked lot{(missed==1?"":"s")}. Entrances need clear ground."
                    :"\nLeave level ground at the front and space above the roof.";
            if(_plots.Any(b=>b.Kind>=13))PlanPieces(occupied,blocked,map,upper);
        }
    }
}
