using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal ShapeWindow Shapes;
    private Button ShapeButton()
    {
        var b = new Button { Content=new TextBlock {Text=InRoomObjects?"Walls & floors  ·  T":"Terrain  ·  T",Foreground=Ui.GoldInk,FontWeight=FontWeight.Bold}, Classes={"accent"},
            HorizontalAlignment=HorizontalAlignment.Stretch, HorizontalContentAlignment=HorizontalAlignment.Center, Margin=new Thickness(4,2,4,4) };
        ToolTip.SetTip(b,InRoomObjects?"Draw walls, floors, railings, pits and furniture in the room.":"Draw paths, lakes, cliffs and plants on the map.");
        b.Click += (_,_)=> StartPaint();
        return b;
    }

    internal async Task ShapePaint(string initial=null)
    {
        if (!TerrainTools || Shapes != null || EventsOn || _painting || _picking || _openPicture == null || (!CanPaint && !InRoomObjects)) return;
        if (_after || _typesView || _mirrorView) { _state.Text="Return to the normal map view first."; return; }
        if (InRoomObjects && (_layerLocked[Math.Max(0,_roomLayer)] || _layerHidden[Math.Max(0,_roomLayer)])) { _state.Text="Show and unlock this layer first."; return; }
        var node = _open;
        bool village=initial=="Generate village";
        bool encounters=initial=="Populate enemies";
        if((village || encounters) && (_open.Kind!=MapKind.Field || UpperPainting || _worldBroken))return;
        if(encounters && _bookBroken){_state.Text="Restore the project's event data before adding enemies.";return;}
        var w = new ShapeWindow(this,village:village,encounters:encounters);
        if(initial!=null && !village && !encounters)w.Material.SelectedItem=initial;
        Shapes=w;
        if(village || encounters)FitGenerator(w);
        try { await w.ShowDialog(this); }
        finally { Shapes=null; }
        if(w.VisitRoom>0 && _open==node && Find(Maps,MapKind.Room,w.VisitRoom) is {} room)
        {
            await Open(room);return;
        }
        if (!w.Accepted || _open!=node) return;
        if(encounters){await CommitPopulation(w);return;}
        await CommitShape(w);
    }

    private sealed record ShapeReady(InteriorEdit Homes,BlendChange Blend);
    // The rooms of its houses and its blended tiles, made ready before anything of the map is changed. Null: refused (said why).
    private async Task<ShapeReady> PrepareShape(ShapeWindow w)
    {
        InteriorEdit homes=null;
        if(w.Style=="Structures" && w.HomeLots.Count>0)
        {
            try { homes=await PlanHomes(w); }
            catch(Exception e) { _state.Text="Interiors could not be created. "+e.Message;return null; }
        }
        try { return new(homes,PrepareBlend(w)); }
        catch(Exception e) { _state.Text="Could not prepare blended tiles. "+e.Message; return null; }
    }

    private async Task CommitShape(ShapeWindow w,ShapeReady ready=null)
    {
        if (InRoomObjects && w.Furnishing) { await w.CommitFurnishing(); return; }
        if (InRoomObjects) { await CommitBatches(w.Batches,"Paint "+w.Style,w.Structural); return; }
        if((ready??=await PrepareShape(w))==null)return;
        var (homes,blend)=ready;
        var tool=_tool;
        _tool=PaintTool.Pencil;
        BeginStroke(default);
        try
        {
            foreach (var (p,v) in w.Output)
            {
                int k=(p.Y<<16)|p.X;
                if (v.Crossing!=null || v.Detail>=0 || v.Stamp!=null || v.Terrain!=null || (v.Foot>0 && SortStamps)) _marksNow[k]=v;
                else _marksNow.Remove(k);
            }
            object snapshot = null;
            if (w.NewTiles.Count > 0)
            {
                snapshot = _tiles.Snapshot();
                try
                {
                    foreach (var words in w.NewTiles)
                    {
                        int expected = _tiles.Count;
                        if (_tiles.Add(words) != expected) throw new InvalidOperationException("The tileset changed. Please preview again.");
                    }
                }
                catch (InvalidOperationException error) { _tiles.Restore(snapshot); _state.Text=error.Message; return; }
            }
            if(blend.After!=null) RestoreSheet(blend.After);
            if(blend.Upper!=null) foreach(var (p,id) in w.Canopy) UpperOf(OpenKey)[p.Y,p.X]=id;
            // New tile IDs become drawable only when Redraw reloads the expanded tileset.
            Apply(w.Output.Select(pair=>(pair.Key.X,pair.Key.Y,pair.Value.Tile)), deferPictures: snapshot != null);
            _painting=false;
            EndStroke(snapshot,w.TerrainPictures.Count>0 || blend.Upper!=null,blend,clearSite:w.Style=="Structures" || w.ClearedBrushCells>0,homes:homes,sky:w.PlannedSky);
            if (snapshot != null) _drawn.Clear();
            if (snapshot != null || w.TerrainPictures.Count > 0 || blend.Upper!=null) await Redraw();
        }
        finally { _painting=false; _tool=tool; UpdateGhost(); UpdateHint(); }
    }

    internal sealed partial class ShapeWindow : Window
    {
        private readonly MainWindow _w;
        private readonly int _width,_height,_cell;
        private readonly bool _room;
        private readonly List<string> _styles=new();
        private readonly List<RoomPiece> _details=new();
        private readonly Dictionary<string,int[,]> _objects=new();
        private readonly Dictionary<string,DecorBook.Group> _groups=new();
        private readonly Stack<HashSet<PixelPoint>> _undo=new();
        private HashSet<PixelPoint> _mask=new(), _before;
        private PixelPoint _anchor,_last;
        private bool _subtract,_dragging;
        private int _generation,_seed=21;
        internal readonly PixelGrid CanvasMap=new() { HorizontalAlignment=HorizontalAlignment.Left, VerticalAlignment=VerticalAlignment.Top };
        internal readonly ComboBox Material=new() { HorizontalAlignment=HorizontalAlignment.Stretch, MaxDropDownHeight=360 };
        internal readonly ComboBox Shape=new() { ItemsSource=new[]{"Freehand","Rectangle","Ellipse"}, SelectedIndex=0, HorizontalAlignment=HorizontalAlignment.Stretch };
        internal readonly Slider _size=new() { Minimum=1, Maximum=15, Value=5, TickFrequency=1, IsSnapToTickEnabled=true };
        internal readonly Slider _density=new() { Minimum=10, Maximum=100, Value=70, TickFrequency=5, IsSnapToTickEnabled=true };
        internal readonly CheckBox Refine=new() { Content="Refine existing terrain" };
        private bool Polishing=>Style=="Polish field";
        private bool Refining => Polishing || AutoTerrain && Refine.IsChecked==true;
        internal readonly CheckBox Strays=new() { Content="Clean dry shore scraps by cliffs", IsChecked=true };
        internal int StrayCount;
        internal readonly ComboBox BankStyle=new() { ItemsSource=new[]{"Grassy shore","Sandy shore","Rocky shore"}, SelectedIndex=0, HorizontalAlignment=HorizontalAlignment.Stretch };
        internal readonly CheckBox Blends=new() {Content="Soft edges", IsChecked=true};
        internal readonly CheckBox _protect=new() { Content="Keep existing scenery", IsChecked=true };
        private readonly TextBlock _note=Muted("");
        private readonly TextBlock _help=Muted("");
        private Button _shuffle;
        internal readonly TextBlock _count=Muted("");
        private readonly TextBlock _dimensions=Head("Width  ·  5");
        private readonly TextBlock _amount=Head("Details  ·  70%");
        internal readonly Button ApplyButton;
        internal bool Accepted, Structural;
        internal readonly Dictionary<PixelPoint,DecorBook.Mark> Output=new();
        internal List<Batch> Batches=new();
        internal string Style=>Material.SelectedItem as string ?? "";
        internal Task Pending=Task.CompletedTask;
        private readonly HashSet<int> _ground=new();
        private int _base;
        private int[] _water=Array.Empty<int>(), _grass=Array.Empty<int>();
        private bool Has(int id)=>_w._openPicture.TilePictures.ContainsKey(id);
        private readonly Picture _original;
        private int Noise(int x,int y,int salt=0)
        {
            uint n=unchecked((uint)(x*374761393+y*668265263+(_seed+salt)*1442695041));
            n=unchecked((n^(n>>13))*1274126177u);
            return (int)((n^(n>>16))%10000);
        }
        private static Button ActionButton(string text, Action run)
        {
            var b=new Button { Content=text, HorizontalContentAlignment=HorizontalAlignment.Center };
            b.Click+=(_,_)=>run(); return b;
        }
        private static StackPanel Row(params Control[] controls)
        {
            var row=new StackPanel { Orientation=Orientation.Horizontal, Spacing=6 };
            foreach(var c in controls) row.Children.Add(c); return row;
        }

        private readonly bool _worldCanvas;
        internal ShapeWindow(MainWindow w,bool studio=false,bool village=false,bool encounters=false,Continent continent=null,bool inline=false,string generator=null,bool build=false)
        {
            if (!inline && !studio && continent == null) ProtectWindow(this,()=>Accepted,"Your preview and settings");
            Inline=inline; BuildWorkspace=build; _w=w; _room=w.InRoomObjects; _cell=_room?8:16;
            _original=w._openPicture.Picture;
            _worldCanvas=continent?.Hubs.Length>1;
            _width=continent?.Width??_original.Width/_cell; _height=continent?.Height??_original.Height/_cell;
            Title="GD Editor  ·  Terrain"; Width=1060; Height=760; MinWidth=830; MinHeight=590;
            ShowInTaskbar=false; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            CanvasMap.CellSize=_cell;
            CanvasMap.Scale=Math.Min(3,Math.Min(680.0/_original.Width,610.0/_original.Height));
            if(_room && w.HasHomeLinks(w._open.Id) && w._ro.Get(w._open.Id).LayoutByte==0)
                CanvasMap.Scale=2.25;
            CanvasMap.Bitmap=Bitmaps.From(_original);
            if (RoomCanvas)
            {
                ApplyButton=ActionButton("Apply room",()=>_w.ApplyPaint(false));
                PaintPanel=RoomPaintPanel();
                return;
            }
            // The game's own paths, banks and water, also where no map of this look has them.
            if (!_room && w.VanillaOnly) foreach (var (id, art) in w._openPicture.Lent) w._openPicture.TilePictures.TryAdd(id, art);
            if (_room) RoomStyles(); else { if (w.UpperPainting) _=w.Painted; AreaStyles(); }
            if (!_room && w.VanillaOnly)
            {
                Blends.IsChecked = false;
                _styles.RemoveAll(s => _objects.TryGetValue(s, out var stamp) && !_w.AllowedBrush(stamp));
                if (!w.UpperPainting) _styles.Insert(0, "Native field");
            }
            if(!_room && CustomField)_styles.InsertRange(Math.Min(2,_styles.Count),["Hills & ramps","Waterfalls","Bridges & tunnels","Structures","Wilderness","Biome brush","Blend biomes","Erase vegetation","Reset ground","Blend terrain","Shuffle vegetation"]);
            if(w.VanillaOnly && !_room && !w.UpperPainting && !_styles.Contains("Polish field"))_styles.Add("Polish field");
            if(inline)
            {
                if(w.VanillaOnly && generator=="Wilderness")generator="Native field";
                AreaGenerator=generator!=null;
                _styles.RemoveAll(name=>AreaGenerator?name!=generator:name is "Wilderness" or "Polish field");
            }
            Material.ItemsSource=_styles; Material.SelectedIndex=0;
            if(build && w.VanillaOnly)Material.SelectedItem=_objects.Keys.FirstOrDefault(k=>k.StartsWith("Buildings & doors"))??_styles[0];
            if(DarkField){Climate.SelectedIndex=DefaultDarkClimate;Species.SelectedIndex=19;}
            ConfigureDarkCollection();
            if(encounters)
            {
                ApplyButton=ActionButton("Put them on the map",()=>{if(ApplyButton.IsEnabled){Accepted=true;Close();}});
                PopulationWindow();return;
            }
            if(village)
            {
                Village=true;
                Material.SelectedItem="Structures";
                ApplyButton=ActionButton("Apply village",()=>{if(ApplyButton.IsEnabled){Accepted=true;Close();}});
                VillageWindow();
                return;
            }
            if(studio)
            {
                Studio=true;
                Material.SelectedItem="Wilderness";
                _protect.IsChecked=false;
                ApplyButton=ActionButton("Apply",()=>_w.FinishGenerator(true));
                ApplyButton.IsEnabled=false;
                return;
            }
            var title=new TextBlock { Text=w._open.Name, FontSize=20, Classes={"title"}, TextWrapping=TextWrapping.Wrap };
            var subtitle=Muted(_room ? $"Room tileset {w._props.Header(w._open.Id)[2]}  ·  Layer {Math.Max(0,w._roomLayer)+1}" :
                $"{MapCatalog.AreaName(w.LookArea)}  ·  {(w.UpperPainting?"Upper":"Lower")} layer");
            _protect.IsVisible=!_room && !w.UpperPainting;
            _protect.IsChecked=!AutoTerrain;
            var grid=new CheckBox { Content="Grid" };
            grid.IsCheckedChanged+=(_,_)=>CanvasMap.ShowGrid=grid.IsChecked==true;
            var undo=ActionButton("Undo",UndoMask);
            var clear=ActionButton("Clear",()=>{ if(Furnishing){ClearFurniture();return;} if(Building){ClearStructures();return;} if(Hills){ClearHills();return;} if(BlendingRegions){ClearRegions();return;} if (_mask.Count>0) _undo.Push(new(_mask)); _mask.Clear(); Refresh(); });
            var reroll=_shuffle=ActionButton("Shuffle",()=>{ _seed++; Refresh(); });
            ApplyButton=ActionButton("Apply shape",()=>{ if (ApplyButton.IsEnabled) { if (Inline) _w.ApplyPaint(false); else { Accepted=true; Close(); } } });
            ApplyButton.Classes.Add("accent"); ApplyButton.Content=new TextBlock { Text="Apply shape", Foreground=Ui.GoldInk, FontWeight=FontWeight.Bold };
            ApplyButton.IsEnabled=false;
            var cancel=ActionButton("Cancel",()=>{ if(Inline)_=_w.AskCancelDraft();else Close(); }); cancel.IsCancel=!Inline;
            var biomeTools=BiomeTools();
            var tools=new StackPanel { Spacing=5, Margin=new Thickness(0,0,12,0), Children={
                title,subtitle,Head("Brushes"),Material,NativeFieldControls(),ResetFloor,BlendScope,EraseKind,BankStyle,DarkCollection,biomeTools,RegionPicker,HillTool,TerraceHeight,ContinueEdges,RebuildHills,FallTool,CrossTool,AutoBridge,StructureTools(),FurnitureTools(),_note,_drawTitle,Shape,_dimensions,_size,_amount,_density,ShowSlopes,
                _protect,Blends,MatchGround,Refine,Strays,Thin,ScatterControls(),(_sketchRow=Row(undo,clear,reroll)),_help,_count } };
            if(inline) PaintPanel=BuildPaintPanel(tools,cancel);
            else
            {
            tools.Children.Insert(0,KeepGround);tools.Children.Insert(0,ClearSite);
            ToolTip.SetTip(KeepGround,"What was under the cleared things comes back. Off: plain ground instead.");
            KeepGround.IsCheckedChanged+=(_,_)=>{if(ClearSite.IsChecked==true)Refresh();};
            var left=new DockPanel { Width=288, Margin=new Thickness(0,0,12,0), Children={
                Docked(new Border { Padding=new Thickness(0,12,0,0),Child=Row(cancel,ApplyButton) },Dock.Bottom),
                new ScrollViewer { Content=tools,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled } } };
            var canvas=new Border { Background=Ui.MapBack, Padding=new Thickness(8), CornerRadius=new CornerRadius(10),
                Child=new ScrollViewer { Content=CanvasMap, HorizontalScrollBarVisibility=ScrollBarVisibility.Auto, VerticalScrollBarVisibility=ScrollBarVisibility.Auto } };
            var bar=new DockPanel { Margin=new Thickness(0,0,0,8), Children={
                Docked(Row(grid,ActionButton("−",()=>CanvasMap.Scale/=1.3),ActionButton("+",()=>CanvasMap.Scale*=1.3)),Dock.Right),
                Head("Preview  ·  "+_width+" × "+_height) } };
            Content=new DockPanel { Margin=new Thickness(18), Children={ Docked(left,Dock.Left), Docked(bar,Dock.Top),canvas } };
            }
            CanvasMap.CellPressed+=(p,r)=>{ if(Polishing)return; if(Instant && _actorInWay && Output.Count==0){_mask.Clear();_undo.Clear();} ShowEdited(); _dragging=true; if(Building)_lotId=Guid.NewGuid().ToString("N"); if(Generating && _whole.IsChecked==true)_drawnArea.IsChecked=true; _regionErase=r; _subtract=r && !BlendingRegions && !Hills && !Building && !Furnishing; _before=new(_mask); _anchor=_last=p; _generation++; ApplyButton.IsEnabled=false; Stroke(p); };
            CanvasMap.CellDragged+=p=>{ if (_dragging) Stroke(p); };
            CanvasMap.CellReleased+=p=>{ if(!_dragging)return; Stroke(p); _dragging=false; if(Furnishing)RecordFurniture();else if(Building)CommitStructure();else if(Hills)CommitHills();else if(BlendingRegions)CommitRegions();else _undo.Push(_before); var overlay=CanvasMap.Overlay; CanvasMap.Overlay=null; (overlay as IDisposable)?.Dispose(); Refresh(); };
            TerraceHeight.SelectedIndex=2;
            HillTool.SelectionChanged+=(_,_)=>Settings();
            ToolTip.SetTip(ContinueEdges,"Let raised strokes continue past the map edge, instead of drawing a closed lip. Close cliff at map edge restores a wall.");
            RebuildHills.Click+=(_,_)=>RebuildSavedHills();
            ToolTip.SetTip(RebuildHills,"Refresh the artwork on saved hills using their existing heights and ramps. Preview first, then Apply. Undo restores the previous edges.");
            FallTool.SelectionChanged+=(_,_)=>{Settings();Refresh();};
            ShowSlopes.IsCheckedChanged+=(_,_)=>Refresh();
            Shape.SelectionChanged+=(_,_)=>Settings();
            Material.SelectionChanged+=(_,_)=>{ if(!Drawing && Pending.IsCompleted && Output.Count==0){_mask.Clear();_undo.Clear();} SwitchRegions(); EnterBiome(); if(Building)Shape.SelectedIndex=1; Refine.IsChecked=false; _protect.IsChecked=!AutoTerrain; Settings(); Refresh(); };
            BankStyle.SelectionChanged+=(_,_)=>Refresh();
            CrossTool.SelectionChanged+=(_,_)=>{ Settings(); Refresh(); };
            AutoBridge.IsCheckedChanged+=(_,_)=>Refresh();
            Blends.IsCheckedChanged+=(_,_)=>{ Settings(); Refresh(); };
            // (on its own it makes new tiles only where they are allowed anyway)
            _native=FitsPaths;MatchGround.IsChecked=!_native;
            ToolTip.SetTip(MatchGround,"Give the grass around paths, lakes and cliffs the colour of the ground they are on: dead grass, sand or dirt. It uses the game's own pictures and colours; a piece the game does not have that way takes one of the free tiles.");
            MatchGround.IsCheckedChanged+=(_,_)=>Refresh();
            ToolTip.SetTip(Blends,"New tiles are mixed so that dirt fades into grass and rock into water. Off: only the game's own hard edges.");
            ToolTip.SetTip(_protect,"Trees, rocks and houses stay. Off: the brush draws over them. Events always stay.");
            Refine.IsCheckedChanged+=(_,_)=>{ if(Inline) Settings(); Refresh(); };
            Strays.IsCheckedChanged+=(_,_)=>Refresh();
            Thin.IsCheckedChanged+=(_,_)=>Refresh();
            ToolTip.SetTip(Thin,"Thin crowded groups and reconnect paths where they stood. Keep individual hand-painted tiles, events and upper artwork.");
            ToolTip.SetTip(Strays,"Remove small isolated shoreline fragments only where the collision grid has no water left.");
            ToolTip.SetTip(Refine,"Preview fresh edges on all saved shapes of this material on the current map. Apply shape commits the preview.");
            BlendScope.SelectionChanged+=(_,_)=>Refresh();
            ResetFloor.SelectionChanged+=(_,_)=>Refresh();
            EraseKind.SelectionChanged+=(_,_)=>Refresh();
            _protect.IsCheckedChanged+=(_,_)=>Refresh();
            _size.ValueChanged+=(_,_)=>Settings();
            _density.ValueChanged+=(_,_)=>{ Settings(); Refresh(); };
            KeyDown+=(_,e)=>{ if(e.Key==Key.Z && e.KeyModifiers==KeyModifiers.Control){UndoMask(); e.Handled=true;} };
            Closed+=(_,_)=>{ _generation++; CanvasMap.Bitmap?.Dispose(); };
            if(AreaGenerator)EnterBiome();
            Settings(); Refresh();
        }
        internal void UndoMask() { if(Furnishing){UndoFurniture();return;} if(Building){UndoStructure();return;} if(Hills){UndoHills();return;} if(BlendingRegions){UndoRegions();return;} if (_undo.TryPop(out var prev)) { _mask=prev; Refresh(); } }
        private void Settings()
        {
            NativeFieldSettings();
            BlendScope.IsVisible=Style=="Blend terrain";
            ResetFloor.IsVisible=Style=="Reset ground";
            EraseKind.IsVisible=Style is "Erase vegetation" or "Shuffle vegetation";
            DarkCollection.IsVisible=UsingBiome || BlendingRegions;
            Thin.IsVisible=Strays.IsVisible=Polishing;
            _protect.IsVisible=!_room && !_w.UpperPainting && !Polishing && !Cleaning && !Finishing;
            Blends.IsVisible=(AutoTerrain || Style=="Grove") && CustomField;
            MatchGround.IsVisible=AutoTerrain || Style=="Native field" && _w.VanillaOnly;
            BankStyle.IsVisible=Style=="Lake" && CustomField && Blends.IsChecked==true;
            Refine.IsVisible=AutoTerrain && _w._decor.Depth.TryGetValue(_w.DepthKey,out var saved) &&
                saved.Values.Any(m=>Matches(m.Terrain));
            bool frame=Style is "Walled chamber" or "Pillared hall";
            if(frame) Shape.SelectedIndex=1;
            Shape.IsEnabled=!frame && !Polishing;
            _size.Minimum=Style=="Biome brush" && Species.SelectedIndex==31?3:1;
            _dimensions.IsVisible=_size.IsVisible=!Polishing && Shape.SelectedIndex==0;
            _dimensions.Text=$"Width  ·  {(int)_size.Value}";
            _amount.Text=$"Details  ·  {(int)_density.Value}%";
            _amount.IsVisible=_density.IsVisible=!Polishing && !Cleaning && !Finishing && Style is not ("Walled chamber" or "Pillared hall" or "3 × 3 terrain" or "Tile pattern") && !Style.StartsWith("Floor ·");
            _shuffle.IsEnabled=_amount.IsVisible || Shuffling;
            if(Shuffling)_shuffle.Content="Reroll";
            else _shuffle.Content="Shuffle";
            _help.Text=frame?"Drag to replace the preview. Apply adds the frame over the current room. Doors stay separate.":"Drag to add. Right-drag to subtract. Each stroke updates the preview.";
            if(Polishing)_help.Text="You see the whole map first. Apply changes it, Cancel leaves it as it was.";
            _note.Text=Style switch {
                "Blend terrain"=>"Soften rough ground edges, round path bends and touch up banks. Keeps the layout and collision.",
                "Shuffle vegetation"=>"Other plants in the same places. With Apply at once off you can shuffle again and again.",
                "Erase vegetation"=>"Brush over leaves or roots to remove the whole tree. Keeps terrain and rocks.",
                "Reset ground"=>"Return to flat, walkable ground. Clears scenery and water. Buildings, events and crossings stay.",
                "Polish field"=>"Draws the edges of shores, cliffs and paths again so that they fit together.",
                "Walled chamber" or "Pillared hall"=>"Drag one rectangle at least 12 × 12 cells. Walls and corners snap to even sizes.",
                "3 × 3 terrain"=>"Uses corners, sides and center from the current brush.",
                "Dirt path" when AutoTerrain && _w.NativeComposite=>"The game's own path pieces, and new corners made of its squares for a narrow path.",
                "Dirt path" when AutoTerrain && _w.VanillaOnly=>"The game's own path pieces. They have no path narrower than 2 tiles: a thinner stroke is widened where there is room.",
                "Dirt path" when AutoTerrain && CustomField=>"Paths join at bends. Drag across a hill to open a ramp through the ledge.",
                "Dirt path"=>"Use a stroke at least 3 tiles wide for both borders.",
                "Lake"=>"Draw water, or refine existing terrain to change its shore.",
                "Cliff"=>"Draw a plateau. Edges shed stones into nearby paths and water.",
                "Grove"=>"Packs whole trees into the shape, then adds smaller details.",
                "Tile pattern"=>"Repeats the active brush. Empty cells keep the existing tile.",
                "Water only"=>"Fills with water and waves. Use Lake on a fitting ground for automatic banks.",
                "Local ground"=>"Uses common nearby ground tiles with matching borders.",
                "Pot clusters"=>"Pots are added as room objects. They do not contain items.",
                _ when _room=>"Uses the game's own room pieces. The preview shows the floor and walls too.",
                _=>"The preview uses this area's graphics. Shuffle to try another arrangement." };
            BiomeSettings();
            RegionSettings();
            HillSettings();
            CrossingSettings();
            FallSettings();
            StructureSettings();
            FurnitureSettings();
            ScatterSettings();
            ClearSite.IsVisible=!_room && !_w.UpperPainting && !AreaGenerator && !Polishing && !Cleaning && !Finishing;
            KeepGround.IsVisible=ClearSite.IsVisible; KeepGround.IsEnabled=ClearSite.IsChecked==true;
            if(NativeBuild){_size.IsVisible=_dimensions.IsVisible=_density.IsVisible=_amount.IsVisible=false;Shape.IsEnabled=false;_note.Text="Place the complete footprint shown under the cursor.";_help.Text="Click to preview a building. Apply keeps it; Discard draft clears it.";}
            if(Inline) UpdatePaintPanel();
        }

        private void Stroke(PixelPoint p)
        {
            void Touch(int x,int y)
            {
                if ((uint)x>=_width || (uint)y>=_height) return;
                if(_subtract) _mask.Remove(new(x,y)); else _mask.Add(new(x,y));
            }
            if(NativeBuild && _objects.TryGetValue(Style,out var nativeStamp))
            {
                _mask=new();
                for(int y=0;y<nativeStamp.GetLength(0);y++)for(int x=0;x<nativeStamp.GetLength(1);x++)Touch(_anchor.X+x,_anchor.Y+y);
            }
            else if (Shape.SelectedIndex==0)
            {
                int n=(int)_size.Value;
                bool sapling=Style=="Biome brush" && Species.SelectedIndex==31 && n==3;
                foreach (var q in LineCells(_last,p))
                {
                    bool castle=Building && IsWallNetwork(HouseTool.SelectedIndex);
                    int h=castle?n+2:n;
                    var r=new PixelRect(q.X-n/2,q.Y-h/2,n,h);
                    for(int y=r.Y;y<r.Bottom;y++) for(int x=r.X;x<r.Right;x++) if(castle || sapling || InEllipse(r,x,y)) Touch(x,y);
                }
            }
            else
            {
                _mask=Style is "Walled chamber" or "Pillared hall" ? new() : new(_before);
                var r=Span(_anchor,p);
                for(int y=r.Y;y<r.Bottom;y++) for(int x=r.X;x<r.Right;x++) if(Shape.SelectedIndex==1 || InEllipse(r,x,y)) Touch(x,y);
            }
            _last=p;
            if(Inline)
            {
                if(!_frameQueued){_frameQueued=true;Pending=LiveFrame();}
                return;
            }
            // PixelGrid scales overlays to the map. A single pixel per cell keeps a
            // 256-square project responsive even while dragging a large rectangle.
            var overlay=new Picture(_width,_height);
            foreach(var q in _mask)
            {
                int i=(q.Y*_width+q.X)*4;
                overlay.Bgra[i]=105; overlay.Bgra[i+1]=195; overlay.Bgra[i+2]=255; overlay.Bgra[i+3]=95;
            }
            var old=CanvasMap.Overlay; CanvasMap.Overlay=Bitmaps.From(overlay); (old as IDisposable)?.Dispose();
        }

        private void Refresh()
        {
            ShowEdited();
            if(Studio) StudioBusy(true);
            Pending=RenderPreview(++_generation);
        }
        private bool _frameQueued;
        internal bool Drawing=>Inline && _dragging;
        private int _frameTime=34;
        private async Task LiveFrame()
        {
            // A large field takes longer to draw: never asked faster than it comes.
            await Task.Delay(_frameTime);
            _frameQueued=false;
            if(!Drawing || _w.Shapes!=this)return;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            await RenderPreview(++_generation);
            _frameTime=(int)Math.Clamp(watch.ElapsedMilliseconds,34,500);
        }

        // Plan on a temporary draft. Only pointer release records an undo step.
        private void WithStroke(Action render)
        {
            if(!Drawing || _mask.Count==0 || Building && HouseTool.SelectedIndex==10){render();return;}
            var mask=_mask;
            var hills=_hillDraft;
            var regions=_regionDraft;
            int plots=_plots.Count;
            _mask=new(mask);
            try
            {
                if(Hills){_hillDraft=new(hills);CommitHills(false);}
                else if(BlendingRegions){_regionDraft=new(regions);CommitRegions(false);}
                else if(Building)CommitStructure(false);
                render();
            }
            finally
            {
                _mask=mask;
                _hillDraft=hills;
                _regionDraft=regions;
                if(_plots.Count>plots)_plots.RemoveRange(plots,_plots.Count-plots);
            }
        }

        private async Task RenderPreview(int gen)
        {
            ClearLotWarning();
            ClearedBrushCells=0; _clearingBlocked.Clear();
            BlockedCells.Clear();PlacementReason=null;_actorInWay=false;
            _trail.Clear();
            _extraTypes.Clear(); _matchFull=false; _grasses.Clear(); _plainMap=null; _wavePic=null; ApplyButton.IsEnabled=false; NewTiles.Clear(); TerrainPictures.Clear(); Extra.Clear(); Canopy.Clear(); _variants.Clear(); Output.Clear(); Batches=new(); Structural=false; _nativeApproxUsed=false; NativeSeamsBefore=NativeSeamsAfter=0; NativeVisualBefore=NativeVisualAfter=0;
            _count.Text=Inline?"Drag on the map to begin.":"Draw on the preview to begin.";
            var pic=_original;
            try
            {
                if (_room && (Furnishing?_furniture.Count>0:_mask.Count>0))
                {
                    _count.Text="Drawing room…";
                    await Task.Delay(65); if(gen!=_generation)return;
                    int id=_w._open.Id, layer=Math.Max(0,_w._roomLayer);
                    var work=_w.ReadWork(id);
                    int n;
                    if(Furnishing)n=Furnish(work,layer);
                    else
                    {
                        Batches=PlanRoom();
                        n=Batches.Sum(b=>b.Items.Count);
                        if(Structural) work.Layers[layer].AddRange(Batches.SelectMany(b=>b.Items));
                        else _w.MergeBatches(work,Batches,layer,_w.SortStamps);
                    }
                    if(n==0 || n>256) { _count.Text=n==0?"No pieces fit. Try a larger area.":"Too many pieces. Draw a smaller area."; SetPicture(pic); return; }
                    work.Shape.Objects[layer].Clear();
                    work.Shape.Objects[layer].AddRange(work.Layers[layer].Select(e=>e.O));
                    if(work.Layers.Sum(l=>l.Count(e=>RoomObjectBytes.IsChest(e.O)))>kMaxChests) { _count.Text="This room would have too many chests."; SetPicture(pic); return; }
                    var error=await GameEngine.RoomTablesFull(id,_w._props.Header(id),work.Shape);
                    if(gen!=_generation)return;
                    if(error!=null){_count.Text=error;SetPicture(pic);return;}
                    var rendered=await GameEngine.Room(id,_w._props.Header(id),work.Shape);
                    if(gen!=_generation)return;
                    if(!rendered.ByTheGame){_count.Text="The game could not draw this room.";SetPicture(pic);return;}
                    pic=rendered.Picture;
                    _count.Text=$"{n} pieces  ·  one undo step"; ApplyButton.IsEnabled=true;
                }
                else if(!_room)
                {
                    if(UsingBiome && !Drawing) { await Task.Delay(Studio?StudioDelay():135); if(gen!=_generation)return; }
                    if(Village){_count.Text="Finding sites and tracing roads…";await Task.Delay(95);if(gen!=_generation)return;}
                    if((Village || _mask.Count>0 || Refining || Generating || Hills || Building && _plots.Count>0 || BlendingRegions && _regionDraft.Count>0) && !_w.UpperPainting && _atlas.Squares==null)
                    {
                        _atlas=await GameEngine.Squares(_w.LookArea);
                        if(gen!=_generation)return;
                    }
                    if(_banks==null && FitsBanks && !_w.UpperPainting)
                    {
                        await ReadNativeBanks();
                        if(gen!=_generation)return;
                    }
                    bool passage=PlanCrossing();
                    if(Finishing)
                    {
                        if(_mask.Count>0)
                        {
                            _regionTiles??=await LoadRegionTiles();
                            if(gen!=_generation)return;
                            PlanFinish();
                        }
                    }
                    else if(Cleaning)
                    {
                        if(Style=="Reset ground" && _mask.Count>0)
                        {
                            if(_known==null)FindProps();
                            if(_known.Values.Any(ClassicBank))
                            {
                                _regionTiles??=await LoadRegionTiles();
                                if(gen!=_generation)return;
                            }
                        }
                        PlanCleanup();
                    }
                    else if(Hills)WithStroke(()=>PaintHills(_hillDraft));
                    else if(Building && (Village || _plots.Count>0 || Drawing && _mask.Count>0 && HouseTool.SelectedIndex!=10))
                    {
                        _masonry??=await LoadMasonry();
                        if(gen!=_generation)return;
                        WithStroke(PlanStructures);
                    }
                    else if(Waterfalls)PlanFalls();
                    else if(BlendingRegions)
                    {
                        if(_regionDraft.Count>0 || Drawing && _mask.Count>0)
                        {
                            _regionTiles??=await LoadRegionTiles();
                            if(gen!=_generation)return;
                            InstallDarkSwatches();
                            WithStroke(()=>PaintRegions());
                        }
                    }
                    else if(UsingBiome)
                    {
                        _regionTiles??=await LoadRegionTiles();
                        if(gen!=_generation)return;
                        InstallDarkSwatches();
                        RouteSummary="";
                        PlanLayers();
                        if(Generating && !Studio && !_refineMode && (Routing || Cascades) &&
                            (_whole.IsChecked==true || _mask.Count>0))FinishWildRoutes();
                    }
                    else if(!passage && (_mask.Count>0 || Refining))
                    {
                        if(NativeSkullTree && CustomField){_regionTiles??=await LoadRegionTiles();if(gen!=_generation)return;}
                        void PaintAreaNow()
                        {
                            if(Polishing)PolishField();
                            else PlanArea();
                            if(!_w.UpperPainting)
                            {
                                if(!Polishing && !AutoTerrain && _protect.IsChecked!=true)PlanTerrain(true);
                                if(!Polishing && ClearSite.IsChecked!=true)ResolveScenery();
                                if(CustomField && !(Polishing && _w.VanillaOnly)) ContactDetails();
                                if(_trail.Count>0)PaintHills(_trail);
                            }
                        }
                        if(ClearSite.IsChecked==true && !_w.UpperPainting && !Polishing) WithClearedBrush(PaintAreaNow);
                        else PaintAreaNow();
                    }
                    if(!passage && CustomField)KeepCrossings();
                                        bool NativePreviewTile(int tile)=>_w.NativeAuthoringTile(tile)||
                        _w.NativeComposite&&tile>=_w._tiles.Count&&tile<_w._tiles.Count+NewTiles.Count;
                    if (_w.VanillaOnly && ((!_w.NativeComposite&&NewTiles.Count>0) || Extra.Count>0 ||
                        Output.Values.Any(m=>!NativePreviewTile(m.Tile)) || Canopy.Values.Any(t=>!_w.NativeAuthoringTile(t))))
                        throw new InvalidOperationException("This needs mixed tiles. Set Allowed to All tiles at the top, or choose another brush.");
                    MatchGroundColor();
                    pic=new Picture(_original.Width,_original.Height);
                    Array.Copy(_original.Bgra,pic.Bgra,pic.Bgra.Length);
                    foreach(var (p,m) in Output)
                        if(!_w.UpperPainting && (_w._openPicture.TilePictures.TryGetValue(m.Tile,out var pixels) || TerrainPictures.TryGetValue(m.Tile,out pixels)))
                            GameEngine.Blit(pic,pixels,p.X*16,p.Y*16);
                    if (_w._upper.TryGetValue(_w.OpenKey,out var upper) && upper.GetLength(0)==_height && upper.GetLength(1)==_width)
                        for(int y=0;y<_height;y++) for(int x=0;x<_width;x++)
                        {
                            int id=_w.UpperPainting && Output.TryGetValue(new(x,y),out var mark)?mark.Tile:Canopy.GetValueOrDefault(new(x,y),upper[y,x]);
                            if(id<0)continue;
                            var px=_w.FieldPixels(new(x,y),id,this); if(px==null)continue;
                            for(int j=0;j<256;j++) if(px[j]>>24>=128)
                            {
                                int i=4*((y*16+j/16)*pic.Width+x*16+j%16);
                                pic.Bgra[i]=(byte)(px[j]>>16);pic.Bgra[i+1]=(byte)(px[j]>>8);pic.Bgra[i+2]=(byte)px[j];
                            }
                        }
                    if(CustomField && _w._upper.TryGetValue(_w.OpenKey,out var top))
                    {
                        _wavePic=pic;
                        _tide=_w.LakePixels(this,top);
                    }
                    if(Hills || Studio && ShowSlopes.IsChecked==true)HillPreview(pic);
                    ApplyButton.IsEnabled=Output.Count>0 || Building && HomeLots.Any(h=>h.OnlyPeople);
                    if(_mask.Count>0) _count.Text=Output.Count==0?"No tiles changed. Check the highlighted footprint and placement settings.":$"{Output.Count} tiles  ·  one undo step";
                    if(Refining) _count.Text=Output.Count==0?(Polishing?"All edges are fine already.":"Corners are already up to date."):$"{Output.Count} tiles  ·  one undo step";
                    if(_w.NativeComposite&&NewTiles.Count>0)_count.Text+=$"\n{NewTiles.Count} original-art corner combinations";
                    if(_w.VanillaOnly && _nativeApproxUsed && Output.Count>0)_count.Text+="\nSome corners are only close: check where Link can walk there.";
                    if(Polishing && Spaced>0)_count.Text+=$"\n{Spaced} crowded groups removed";
                    if(Polishing && PathHoles>0)_count.Text+=$"\n{PathHoles} path tiles restored";
                    if(Polishing && StrayCount>0)_count.Text+=$"\n{StrayCount} stray water tiles cleared";
                    if(UsingBiome)_count.Text=Output.Count==0?(Studio?"No changes. Check coverage and overwrite options.":_plantReason??"No open ground here. Try a larger shape."):$"{Output.Count} cells  ·  one undo step";
                    if(!Studio && Generating && RouteSummary.Length>0)_count.Text+="\n"+RouteSummary;
                    if(BlendingRegions && _regionDraft.Count>0)
                        _count.Text=Output.Count==0?"No open ground changed.":$"{Output.Count} cells  ·  one undo step";
                    if(Finishing && _mask.Count>0 && Output.Count==0)_count.Text=Shuffling?"No matching plants to reroll here.":"No rough edges or open ground here.";
                    if(Cleaning && _mask.Count>0 && Output.Count==0)_count.Text=Style=="Erase vegetation"?"No removable vegetation here.":"Already clear or protected.";
                    if(passage)_count.Text=_crossStatus;
                    if(Waterfalls)_count.Text=_fallStatus;
                    if(Building)_count.Text=Village?VillageStatus:_plots.Count==0 && !Drawing?HouseTool.SelectedIndex>=13?"Drag to assemble pieces.":"Click for a building or drag to size it. Leave room below the door.":_structureStatus;
                    if(Village && HomeLots.Count>0)_count.Text+=$"\n{HomeLots.Sum(h=>h.Floors)} linked interior floors";
                    if(Building && HomeLots.Any(h=>h.Populate))
                    {
                        int hosts=HomeLots.Count(h=>h.Populate),wares=2*HomeLots.Count(h=>h.Populate && h.Kind==1);
                        _count.Text+=$"\n{hosts} indoor resident{(hosts==1?"":"s")}"+(wares>0?$"  ·  {wares} items for sale":"");
                    }
                    if(Extra.Count>0) _count.Text+=$"\n{Extra.Count} custom blends";
                    if(NewTiles.Count>0) _count.Text+=$"\n{NewTiles.Count} new tiles  ·  {OverworldTiles.MaxTiles-_w._tiles.Count-NewTiles.Count} slots left";
                    if(_matchFull)_count.Text+="\nNo room for more tiles: the rest keeps its green edges.";
                }
                if(Drawing)ApplyButton.IsEnabled=false;
                if(Inline && !Drawing && Instant && (Cleaning || Finishing) && Output.Count==0)
                {
                    // A miss must not carry its mask to the next tool or consume Ctrl+Z.
                    _mask.Clear();
                    _undo.Clear();
                }
                PlacementFeedback();
                UpdateReview();
                SetPicture(pic);
            }
            catch(Exception e){ if(gen==_generation){ApplyButton.IsEnabled=false;_count.Text=e.Message; SetPicture(_original);} }
            finally { if(Studio && gen==_generation)StudioBusy(false); }
        }
        private void SetPicture(Picture pic)
        {
            if(_room)
            {
                var relief=_w._places?.Room(_w._open.Id)?.Relief;
                var front=HomeExit.Find(_w._open.Id,_w.BookModel.Events,_w._places);
                if(relief?.Home?.Valid==true || front!=null)pic=CaveGrowth.Preview(pic,relief,front:front);
            }
            Bitmaps.Update(CanvasMap.Bitmap,pic,new PixelRect(0,0,pic.Width,pic.Height));
            CanvasMap.InvalidateVisual();
            if(Inline) _w._map.InvalidateVisual();
        }
    }
}
