using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly ToggleButton _editorTab=new(){Content="Map",IsChecked=true};
    internal readonly ToggleButton OverviewTab=new(){Content="World Overview"};
    internal OverviewPanel _overview;
    private Panel _pages;
    private Control _mapTools;

    // The title stays over both pages (the window is moved and closed by it), then one row: the pages, and the map's tools.
    private Control EditorPages(Control title,Control tools,Control editor)
    {
        _pages=new Panel{Children={editor,_planLayer}};
        _storyTab.Content=LegacyStoryEnabled?"Story Overview":"Story";
        _storyTab.Name=LegacyStoryEnabled?"StoryTab":"CampaignTab";
        var tabs=new StackPanel{Orientation=Orientation.Horizontal,Spacing=5,Margin=new Thickness(10,4,6,4),
            Children={_editorTab,OverviewTab,DungeonTab,_storyTab}};
        ToolTip.SetTip(OverviewTab,"All the maps side by side, as they join each other");
        _storyTab.Click += (_, _) => EnterStory();
        _mapTools=tools;
        _editorTab.Click+=(_,_)=>ShowEditor();
        OverviewTab.Click+=(_,_)=>ShowOverview();
        DungeonTab.Click+=(_,_)=>DungeonOverviewAction=EnterDungeonOverview();
        ToolTip.SetTip(DungeonTab,"All floors of a dungeon and its rooms, and the maps outside that lead to it");
        Closed+=(_,_)=>_overview?.Stop();
        var guide = Ui.IconButton(("M2 4 Q7 2 12 5 Q17 2 22 4 V20 Q17 18 12 21 Q7 18 2 20 Z M12 5V21",true),
            "Guide", "How everything works, with pictures and walkthroughs (Ctrl+F1)", () => OpenGuide(home:true));
        guide.Margin = new Thickness(0,4,8,4);
        guide.Padding = new Thickness(8,4);
        // One navigation/tool row. On a smaller window keep all page commands
        // in a compact picker rather than permanently stealing a second row.
        var pageFlyout=new Flyout();
        var picker=new Button{Name="CompactPagePicker",Content="Pages ▾",Flyout=pageFlyout,Margin=new Thickness(8,3,4,3),IsVisible=false};
        ToolTip.SetTip(picker,"Map, World Overview, Dungeon Overview and Story");
        var tabHost=new ContentControl{Content=tabs};
        var navigation=new StackPanel{Orientation=Orientation.Horizontal,Children={tabHost,picker}};
        var scroll=new ScrollViewer{Content=tools,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
        var row=new DockPanel{Name="SingleNavigationRibbon",LastChildFill=true,Children={Docked(guide,Dock.Right),Docked(navigation,Dock.Left),scroll}};
        foreach(var b in tabs.Children.OfType<Button>())b.Click+=(_,_)=>pageFlyout.Hide();
        row.SizeChanged+=(_,e)=>{
            bool compact=e.NewSize.Width<1640;
            if(compact&&tabHost.Content==tabs){tabHost.Content=null;tabs.Orientation=Orientation.Vertical;pageFlyout.Content=tabs;picker.IsVisible=true;}
            else if(!compact&&pageFlyout.Content==tabs){pageFlyout.Hide();pageFlyout.Content=null;tabs.Orientation=Orientation.Horizontal;tabHost.Content=tabs;picker.IsVisible=false;}
        };
        return new DockPanel{Background=Ui.Head,Children={Docked(title,Dock.Top),Docked(row,Dock.Top),_pages}};
    }
    internal void ShowOverview()
    {
            ClosePlan();
            CloseCampaign();
            CloseStory();
            OverviewTab.IsChecked=true;
            if(_overview!=null)return;
            if(_openPicture==null || _painting || _picking || _committingPaint)
            {OverviewTab.IsChecked=false;return;}
            _inspector?.Close();
            _editorTab.IsChecked=false;
            _overview=new OverviewPanel(this);
            _pages.Children[0].IsVisible=false;
            _mapTools.IsVisible=false;
            _tourTargets["menu"].IsEnabled=false;   // (they work on the open map)
            _pages.Children.Add(_overview);
            _overview.Start();
    }
    internal void ShowEditor()
    {
        ClosePlan();
        CloseCampaign();
        CloseStory();
        if(_overview!=null){_overview.Stop();_pages.Children.Remove(_overview);_overview=null;_tourTargets["menu"].IsEnabled=!PaintingOnMap;}
        _pages.Children[0].IsVisible=true;
        _mapTools.IsVisible=true;
        _editorTab.IsChecked=true;OverviewTab.IsChecked=false;
    }

    internal sealed class Sheet(int id,string title,int x,int y,int width,int height,MapNode node=null)
    {
        internal readonly int Id=id;
        internal readonly string Title=title;
        internal readonly MapNode Node=node;
        internal Rect Box=new(x,y,width,height);
        // Its place among the maps put side by side (a project's), and whether it has none yet.
        internal PixelPoint? Cell;
        internal bool Loose;
        internal readonly HashSet<int> Links=[];
        internal readonly List<Point> Doors=[];
        internal readonly List<ScriptEvent> Stories=[];
        internal readonly List<string> Warnings=[];
        internal bool Open;
        internal Picture Coverage;
        internal readonly List<(Point A,Point B)> Seams=[];
        internal readonly List<Rect> Bridges=[];
        // Check tile pairs on the shared edge. This is a conservative estimate,
        // since some terrain can only be traversed with equipment or events.
        internal void CheckSeam(Sheet b)
        {
            if(!Open || !b.Open || !Touches(b) || Coverage==null || b.Coverage==null)return;
            bool east=Cell is {} c && b.Cell is {} d?d.X==c.X+1:Box.Right==b.Box.Left;
            if(!east && (Cell is {} e && b.Cell is {} f?f.Y!=e.Y+1:Box.Bottom!=b.Box.Top))return;
            int start=(int)(east?Math.Max(Box.Top,b.Box.Top):Math.Max(Box.Left,b.Box.Left));
            int end=(int)(east?Math.Min(Box.Bottom,b.Box.Bottom):Math.Min(Box.Right,b.Box.Right));
            Point At(int k)=>east?new(Box.Right,k):new(k,Box.Bottom);
            bool Clear(int k)
            {
                var p=At(k);
                bool Free(Sheet sheet,int x,int y)
                {
                    int col=x-(int)sheet.Box.X,row=y-(int)sheet.Box.Y;
                    var pic=sheet.Coverage;
                    return (uint)col<pic.Width && (uint)row<pic.Height && pic.Bgra[(row*pic.Width+col)*4+3]==0;
                }
                return Free(this,(int)p.X-(east?1:0),(int)p.Y-(east?0:1)) && Free(b,east?(int)b.Box.Left:(int)p.X,east?(int)p.Y:(int)b.Box.Top);
            }
            bool any=false;
            for(int k=start;k<end;)
            {
                if(!Clear(k)){k++;continue;}
                int first=k++;
                while(k<end && Clear(k))k++;
                any=true;Seams.Add((At(first),At(k)));
                // (two maps not as large: what is between them on the page is nothing in the game)
                var over=east?new Vector(b.Box.Left-Box.Right,0):new Vector(0,b.Box.Top-Box.Bottom);
                if(over!=default){Seams.Add((At(first)+over,At(k)+over));Bridges.Add(new Rect(At(first),At(k)+over));}
            }
            if(any || Links.Contains(b.Id) || b.Links.Contains(Id))return;
            Warnings.Add("No clear edge tiles detected toward "+b.Title);
            b.Warnings.Add("No clear edge tiles detected toward "+Title);
        }
        internal WriteableBitmap Image,Mask;
        internal bool Touches(Sheet b)
        {
            if(Loose || b.Loose)return false;
            if(Cell is {} c && b.Cell is {} d)return Math.Abs(c.X-d.X)+Math.Abs(c.Y-d.Y)==1;
            var a=Box;var r=b.Box;
            return (a.Right==r.Left || r.Right==a.Left) && a.Top<r.Bottom && r.Top<a.Bottom ||
                (a.Bottom==r.Top || r.Bottom==a.Top) && a.Left<r.Right && r.Left<a.Right;
        }
        internal void Release(){Image?.Dispose();Mask?.Dispose();Image=Mask=null;Coverage=null;Seams.Clear();Bridges.Clear();Warnings.RemoveAll(w=>w.StartsWith("No clear edge tiles") || w.StartsWith("Artwork unavailable"));}
    }
    internal sealed record Spread(string Name,List<Sheet> Maps,bool Grid=true);

    private List<Spread> WorldSheets(bool moving=false)
    {
        List<Spread> worlds=[];
        foreach(var group in _project.Maps.GroupBy(m=>m.Region?.Group))
        {
            var list=group.OrderBy(m=>m.Region?.Row).ThenBy(m=>m.Region?.Column).ToList();
            bool grid=group.Key!=null;
            int cols=(int)Math.Ceiling(Math.Sqrt(list.Count));
            var sheets=new List<Sheet>();
            for(int i=0;i<list.Count;i++)
            {
                var m=list[i];var node=Find(Maps,MapKind.Field,m.Id);
                sheets.Add(new(m.Id,node?.Label??m.Name,m.Region?.Column??i%cols,m.Region?.Row??i/cols,m.Width,m.Height,node)
                    {Open=m.Region?.Open==true,Loose=!grid,Cell=grid?new PixelPoint(m.Region.Column,m.Region.Row):null});
            }
            var xs=sheets.GroupBy(m=>m.Box.X).ToDictionary(g=>g.Key,g=>g.Max(m=>m.Box.Width));
            var ys=sheets.GroupBy(m=>m.Box.Y).ToDictionary(g=>g.Key,g=>g.Max(m=>m.Box.Height));
            // A column or a row with no map in it: the ones on both sides of it do not touch.
            foreach(var line in grid?new[]{xs,ys}:[])
                for(double k=line.Keys.Min();k<line.Keys.Max();k++)line.TryAdd(k,12);
            foreach(var m in sheets)
            {
                var b=m.Box;
                m.Box=new(xs.Where(t=>t.Key<b.X).Sum(t=>t.Value+(grid?0:3)),ys.Where(t=>t.Key<b.Y).Sum(t=>t.Value+(grid?0:3)),b.Width,b.Height);
            }
            if(grid && moving)
            {
                // The maps with no place yet, beside: to be dragged from there.
                double x=sheets.Max(m=>m.Box.Right)+12,y=0,wide=0,tall=Math.Max(64,sheets.Max(m=>m.Box.Bottom));
                foreach(var m in _project.Maps.Where(m=>m.Region==null))
                {
                    if(y>0 && y+m.Height>tall){x+=wide+6;y=wide=0;}
                    var node=Find(Maps,MapKind.Field,m.Id);
                    sheets.Add(new(m.Id,node?.Label??m.Name,(int)x,(int)y,m.Width,m.Height,node){Loose=true});
                    y+=m.Height+6;wide=Math.Max(wide,m.Width);
                }
            }
            worlds.Add(new(grid?sheets[0].Node?.Parent?.Name??list[0].Name:"Other project maps",sheets,grid));
        }
        foreach(var same in worlds.GroupBy(w=>w.Name).Where(g=>g.Count()>1).ToList())
        {
            int n=0;
            foreach(var w in same)worlds[worlds.IndexOf(w)]=w with{Name=w.Name+"  ·  "+ ++n};
        }
        for(int start=0;start<128;start+=64)
        {
            var sheets=new List<Sheet>();
            for(int i=start;i<start+64;i++)
            {
                var node=Find(Maps,MapKind.Area,i);if(node==null)continue;
                int size=MapCatalog.IsLarge(i)?64:32;
                sheets.Add(new(i,node.Label,i%8*32,i%64/8*32,size,size,node){Open=true});
            }
            if(sheets.Count!=0)worlds.Add(new(start==0?"Light World":"Dark World",sheets));
        }
        foreach(var world in worlds)
        {
            foreach(var m in world.Maps)
            {
                bool field=m.Node?.Kind==MapKind.Field;
                if(!field)foreach(var d in _ow.Entrances.Concat(_ow.Holes).Where(d=>d.Area==m.Id))
                    m.Doors.Add(new(d.X+.5,d.Y+.5));
                string key=field?EventBook.FieldKey(m.Id):EventBook.MapKey(false,m.Id);
                m.Stories.AddRange(_book.Events.Where(e=>e.Map==key));
                foreach(var ev in m.Stories)
                foreach(var c in ev.Pages.SelectMany(p=>p.Commands).Where(c=>c.Op=="transfer"))
                {
                    m.Doors.Add(new(ev.X+.5,ev.Y+.5));
                    if(c.Arg(0)!=3)continue;
                    if(_project.Map(c.Arg(1)) is not {} target){m.Warnings.Add($"{ev.Name} leads to a missing map.");continue;}
                    if((uint)c.Arg(2)>=target.Width || (uint)c.Arg(3)>=target.Height)
                        m.Warnings.Add($"{ev.Name} lands outside {target.Name}.");
                    if(field)m.Links.Add(target.Id);
                }
            }
            ValidateLinks(world);
        }
        return worlds;
    }
    internal static void ValidateLinks(Spread world)
    {
        foreach(var m in world.Maps)
        foreach(var b in world.Maps.Where(x=>x!=m))
        {
            if(m.Box.Intersects(b.Box))m.Warnings.Add("Overlaps "+b.Title);
            if(m.Links.Contains(b.Id) && !b.Links.Contains(m.Id))m.Warnings.Add("One-way transfer to "+b.Title);
            if(world.Grid && m.Touches(b) && !(m.Open && b.Open) && !m.Links.Contains(b.Id) && !b.Links.Contains(m.Id))
                m.Warnings.Add("No direct route to "+b.Title);
        }
    }

    private async Task<(Picture art,Picture mask)> ReadSheet(Sheet m)
    {
        bool field=m.Node.Kind==MapKind.Field;
        int key=field?FieldKey(m.Id):m.Id;
        var lower=_work.GetValueOrDefault(key)??LoadTiles(key);
        var upper=UpperOf(key);
        var types=field?_project.TypesOf(_project.Map(m.Id)):null;
        var pixels=await LayeredMapPicture(m.Id,field);
        var mask=new Picture(lower.GetLength(1),lower.GetLength(0));
        var blocked=new Dictionary<int,bool>();
        for(int y=0;y<mask.Height;y++)for(int x=0;x<mask.Width;x++)
        {
            int id=upper[y,x],t=lower[y,x];
            if(!blocked.TryGetValue(t,out bool solid))
                blocked[t]=solid=t is >=BookMap.OwnBase and <BookMap.KeptBase?types?.ElementAtOrDefault(t-BookMap.OwnBase)!=0:
                    t>=0 && BookMap.GameTile(t)<_tiles.Count && _tiles.Types(BookMap.GameTile(t)).Any(v=>v is not (0 or 0x40 or 0x48 or 0x4a or 0x4b));
            if(solid || _project.UpperSolid?.Contains(id)==true)MarkCollision(mask,x,y);
        }
        return (pixels,mask);
    }

    private async Task<Picture> LayeredMapPicture(int id, bool field)
    {
        var ground = await MapPictureOf(field ? EventBook.FieldKey(id) : EventBook.MapKey(false, id));
        var upper = UpperOf(field ? FieldKey(id) : id);
        if (ground == null || !upper.Cast<int>().Any(tile => tile >= 0)) return ground;

        var art = new Picture(ground.Width, ground.Height);
        ground.Bgra.CopyTo(art.Bgra, 0);
        var native = await GameEngine.UpperTiles(field ? _project.Map(id).Look : id, upper.Cast<int>());
        var own = field ? OwnOf(id) : null;
        for (int y = 0; y < upper.GetLength(0); y++)
            for (int x = 0; x < upper.GetLength(1); x++)
            {
                int tile = upper[y, x];
                if (tile < 0) continue;
                var pixels = tile is >= BookMap.OwnBase and < BookMap.KeptBase
                    ? own?.Pictures.ElementAtOrDefault(tile - BookMap.OwnBase) : native.GetValueOrDefault(tile);
                CompositeTile(art, pixels, x * 16, y * 16);
            }
        return art;
    }
    private static void MarkCollision(Picture p,int x,int y)
    {
        int k=4*(y*p.Width+x);p.Bgra[k]=95;p.Bgra[k+1]=54;p.Bgra[k+2]=255;p.Bgra[k+3]=255;
    }
    internal sealed partial class OverviewPanel:DockPanel
    {
        private readonly MainWindow _owner;
        private readonly List<Spread> _worlds;
        private readonly Func<Sheet,Task<(Picture art,Picture mask)>> _read;
        internal readonly ComboBox Picker=new(){Width=214};
        internal readonly Mosaic View=new();
        private readonly StackPanel _details=new(){Spacing=9,Margin=new Thickness(15)};
        private readonly TextBlock _status=Note("");
        private int _version;
        internal Task Pending=Task.CompletedTask;
        private static TextBlock Note(string label)=>new(){Text=label,Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap};
        private static Button ActionButton(string text,Action invoke)
        {
            var b=new Button{Content=text};b.Click+=(_,_)=>invoke();return b;
        }
        internal OverviewPanel(MainWindow owner,Spread preview=null,Func<Sheet,Task<(Picture,Picture)>> read=null)
        {
            _owner=owner;_worlds=preview==null?owner.WorldSheets():[preview];_read=read??owner.ReadSheet;
            Background=Ui.Bg;
            Picker.ItemsSource=_worlds.Select(w=>w.Name).ToArray();
            Picker.SelectedIndex=Math.Max(0,_worlds.FindIndex(w=>w.Maps.Any(m=>m.Node==owner._open)));
            Picker.SelectionChanged+=(_,_)=>{if(!_filling)Start();};
            var bar=new WrapPanel{Margin=new Thickness(8),Children={Picker,
                ActionButton("−",()=>View.Zoom(.8)),ActionButton("+",()=>View.Zoom(1.25)),ActionButton("Fit World",()=>View.Fit())}};
            void Layer(string label,bool initial,Action<bool> apply)
            {
                var c=new CheckBox{Content=label,IsChecked=initial,Margin=new Thickness(8,0)};
                apply(initial);c.IsCheckedChanged+=(_,_)=>{apply(c.IsChecked==true);View.InvalidateVisual();};bar.Children.Add(c);
            }
            Layer("Connections",true,b=>View.Routes=b);
            Layer("Boundaries",true,b=>View.Edges=b);
            Layer("Names",true,b=>View.Names=b);
            Layer("Entrances",false,b=>View.Doors=b);
            Layer("Collision",false,b=>View.Collision=b);
            PaintWorld.Click+=(_,_)=>Pending=OpenSketch();
            bar.Children.Add(PaintWorld);
            if(preview==null)
            {
                AddMoving(bar);
                AddStoryLayer(bar);
                bar.Children.Add(ActionButton("Generate world",async ()=>{
                    if(_owner.Shapes!=null || _owner._open?.Kind!=MapKind.Field || _owner.UpperPainting)
                    {_status.Text="Finish what you are doing and open an outside map of your own with its ground layer first.";return;}
                    _owner.ShowEditor();await _owner.OpenContinent();
                }));
            }
            Children.Add(Docked(bar,Dock.Top));
            if(preview==null){var editBar=new WrapPanel{Name="OverviewDirectToolbar",Margin=new Thickness(8,0,8,6),ItemSpacing=4,LineSpacing=4};AddTilePainting(editBar);Children.Add(Docked(editBar,Dock.Top));}
            _status.Margin=new Thickness(12,6);
            Children.Add(Docked(_status,Dock.Bottom));
            Children.Add(Docked(new Border{Width=248,Background=Ui.Island,Child=new ScrollViewer{Content=_details}},Dock.Right));
            Children.Add(View);
            View.Changed=Inspect;View.Activate=Edit;
        }
        internal void Start()
        {
            if(Picker.SelectedIndex<0)return;
            Stop();var world=_worlds[Picker.SelectedIndex];
            View.World=world;View.Selected=world.Maps.FirstOrDefault(m=>m.Node==_owner._open)??world.Maps.First();
            PaintWorld.IsEnabled=false;
            OfferMoving();View.Moving=MoveMaps.IsChecked==true && CanMove;
            if(View.Moving && world.Grid){_worlds[Picker.SelectedIndex]=world=_owner.WorldSheets(true).Find(w=>w.Maps[0].Id==world.Maps[0].Id && w.Grid)??world;View.World=world;View.Selected=world.Maps.Find(m=>m.Id==View.Selected.Id)??world.Maps[0];}
            View.Fit();Inspect();Pending=Load(world,_version);
        }
        internal void Stop()
        {
            FinishWorldTiles();
            ++_version;
            if(View.World!=null)foreach(var m in View.World.Maps)m.Release();
            View.World=null;
        }
        private async Task Load(Spread world,int version)
        {
            int count=0;
            foreach(var m in world.Maps.OrderByDescending(m=>m==View.Selected))
            {
                if(version!=_version)return;
                ++count;
                if(m.Image!=null)continue;   // (kept from before a map was moved)
                _status.Text=$"Drawing {count} / {world.Maps.Count}    {m.Title}";
                try
                {
                    var (art,mask)=await _read(m);
                    if(version!=_version)return;
                    m.Image=Bitmaps.From(art);m.Mask=Bitmaps.From(mask);m.Coverage=mask;
                }
                catch(Exception e)
                {
                    if(version!=_version)return;
                    m.Warnings.Add("Artwork unavailable. "+e.Message);
                }
                View.InvalidateVisual();
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(()=>{},Avalonia.Threading.DispatcherPriority.Background);
            }
            if(version!=_version)return;
            if(world.Grid)
                foreach(var m in world.Maps)foreach(var b in world.Maps)m.CheckSeam(b);
            View.InvalidateVisual();
            bool supported=Draft!=null?Accept!=null:
                world.Grid && !world.Maps.Any(m=>m.Loose) && world.Maps.All(m=>m.Node?.Kind==MapKind.Field);
            PaintWorld.IsEnabled=supported && world.Maps.All(m=>m.Image!=null);
            ToolTip.SetTip(PaintWorld,supported?"Sketch across map borders and preview before applying":
                Draft!=null?"This preview is read-only. Open the generator to sketch terrain.":"Choose a generated project world first.");
            _status.Text=View.Moving?"Drag a map to a side of another one: Link walks from one to the other. Away from them all, it is on its own. Ctrl+Z takes it back.":
                $"{count} {(count==1?"map":"maps")}    ·    Drag to pan    ·    Scroll to zoom"+(View.Selected.Node!=null?"    ·    Double-click to edit":"    ·    Terrain preview only");
            Inspect();
        }
        private async void Edit(Sheet m)
        {
            if(m.Node==null)return;
            if(_owner.Shapes!=null && m.Node!=_owner._open)
            {_status.Text="Your draft is still open. Apply or cancel it in Map Editor before changing maps.";return;}
            _owner.ShowEditor();
            if(m.Node!=_owner._open){_owner.HideGenerators();await _owner.Open(m.Node);_owner.ShowInTree(m.Node);}
        }
        private void Inspect()
        {
            var m=View.Selected;var world=View.World;
            var items=_details.Children;items.Clear();
            void Heading(string text)=>items.Add(new TextBlock{Text=text,Foreground=Ui.Gold,FontWeight=FontWeight.SemiBold,TextWrapping=TextWrapping.Wrap});
            Heading(m.Title);items.Add(Note($"{m.Box.Width} × {m.Box.Height} tiles   ·   {m.Doors.Distinct().Count()} entrances"));
            if(m.Node!=null)items.Add(ActionButton("Edit map",()=>Edit(m)));
            if(View.ShowStories)InspectStories(m,Heading);
            Heading("Neighbors");
            if(View.Moving)InspectSides(m);
            var near=world.Maps.Where(t=>t!=m && (world.Grid && m.Touches(t) || m.Links.Contains(t.Id) || t.Links.Contains(m.Id))).ToList();
            foreach(var b in near.Where(b=>!View.Moving || !m.Touches(b)))
            {
                string side=m.Cell is {} c && b.Cell is {} d && m.Touches(b)?d.X<c.X?"←":d.X>c.X?"→":d.Y>c.Y?"↓":"↑":!world.Grid || !m.Touches(b)?"↗":b.Box.Right==m.Box.Left?"←":b.Box.Left==m.Box.Right?"→":b.Box.Top==m.Box.Bottom?"↓":"↑";
                items.Add(ActionButton(side+"  "+b.Title,()=>View.Select(b,true)));
            }
            if(near.Count==0 && !View.Moving)items.Add(Note("No neighboring maps found."));
            Heading("Connection warnings");
            foreach(var s in m.Warnings.Distinct())items.Add(Note(s));
            if(m.Warnings.Count==0)items.Add(Note("No issues detected on this map."));
            foreach(var t in world.Maps.Where(t=>t!=m && t.Warnings.Count>0))
                items.Add(ActionButton($"!  {t.Title} ({t.Warnings.Count})",()=>View.Select(t,true)));
            Heading("Reading the map");
            items.Add(Note("Green lines show transfers. Blue edge marks show likely crossings. Gold dots mark entrances. Red tiles indicate nonstandard ground or solid upper tiles. Shared borders do not guarantee a walkable path."));
        }
    }
    internal sealed partial class Mosaic:Control
    {
        internal Spread World;
        internal Sheet Selected;
        internal Action Changed;
        internal Action<Sheet> Activate;
        internal bool Routes,Edges,Names,Doors,Collision;
        internal double Scale=1;
        internal Vector Offset;
        internal Func<PixelPoint,bool,bool> BeginStroke;
        internal Action<PixelPoint> DragStroke;
        internal Action EndStroke;
        internal Action<DrawingContext> DrawGuide;
        internal Action<PixelPoint?> DirectHover;
        internal Action<Sheet,PixelPoint> RequestContext;
        private bool _brushing;
        private PixelPoint TileAt(Point p)=>new((int)Math.Floor((p.X-Offset.X)/Scale),(int)Math.Floor((p.Y-Offset.Y)/Scale));
        private void EndBrush(){if(!_brushing)return;_brushing=false;EndStroke?.Invoke();}
        private Point? _drag;
        private bool _fit=true;
        internal Mosaic()
        {
            ClipToBounds=true;RenderOptions.SetBitmapInterpolationMode(this,BitmapInterpolationMode.None);
            SizeChanged+=(_,_)=>{if(_fit)Fit();CenterPendingStory();};
            PointerWheelChanged+=(_,e)=>{Zoom(Math.Pow(1.18,e.Delta.Y),e.GetPosition(this));e.Handled=true;};
            PointerPressed+=(_,e)=>{
                var p=e.GetPosition(this);
                var m=World?.Maps.FirstOrDefault(t=>Box(t).Contains(p));
                var buttons=e.GetCurrentPoint(this).Properties;
                if(m!=null && buttons.IsRightButtonPressed && RequestContext!=null){RequestContext(m,TileAt(p));e.Handled=true;return;}
                if(m!=null && !buttons.IsMiddleButtonPressed && BeginStroke?.Invoke(TileAt(p),buttons.IsRightButtonPressed)==true)
                {
                    _brushing=true;e.Pointer.Capture(this);e.Handled=true;return;
                }
                _storyPress=ShowStories && buttons.IsLeftButtonPressed ? StoryAt(p) : null;
                if(_storyPress==null && m!=null){Select(m,false);if(e.ClickCount==2){Activate(m);return;}}
                if(_storyPress==null && buttons.IsLeftButtonPressed && Lift(m,p)){e.Pointer.Capture(this);return;}
                _drag=p;e.Pointer.Capture(this);
            };
            PointerMoved+=(_,e)=>{
                DirectHover?.Invoke(TileAt(e.GetPosition(this)));
                if(_brushing){DragStroke(TileAt(e.GetPosition(this)));return;}
                if(MoveLifted(e.GetPosition(this)))return;
                if(_drag is not {} start)return;
                var p=e.GetPosition(this);
                if(_storyPress!=null && ((Vector)(p-start)).Length<4)return;
                _storyPress=null;Offset+=p-start;_drag=p;_fit=false;InvalidateVisual();
            };
            PointerReleased+=(_,e)=>{
                var clicked=_storyPress;
                EndBrush();LetGo();_drag=null;_storyPress=null;e.Pointer.Capture(null);
                if(clicked!=null && ShowStories && StoryAt(e.GetPosition(this))==clicked)
                {e.Handled=true;OpenStory?.Invoke(clicked.Id);}
            };
            PointerCaptureLost+=(_,_)=>{EndBrush();CancelMove();_drag=null;_storyPress=null;};
            PointerExited+=(_,_)=>DirectHover?.Invoke(null);
        }
        private Rect Box(Sheet m)=>new(m.Box.X*Scale+Offset.X,m.Box.Y*Scale+Offset.Y,m.Box.Width*Scale,m.Box.Height*Scale);
        internal void Select(Sheet m,bool center)
        {
            Selected=m;if(center){Offset+=new Point(Bounds.Width/2,Bounds.Height/2)-Box(m).Center;_fit=false;}
            Changed();InvalidateVisual();
        }
        internal void Fit()
        {
            _fit=true;if(World==null || Bounds.Width<40 || Bounds.Height<40)return;
            double w=World.Maps.Max(m=>m.Box.Right),h=World.Maps.Max(m=>m.Box.Bottom);
            Scale=Math.Min((Bounds.Width-32)/w,(Bounds.Height-32)/h);
            Offset=new((Bounds.Width-w*Scale)/2,(Bounds.Height-h*Scale)/2);InvalidateVisual();
        }
        internal void Zoom(double factor,Point? cursor=null)
        {
            _fit=false;var p=cursor??new Point(Bounds.Width/2,Bounds.Height/2);
            double s=Math.Clamp(Scale*factor,.05,64);
            Offset=new(p.X-(p.X-Offset.X)*s/Scale,p.Y-(p.Y-Offset.Y)*s/Scale);Scale=s;InvalidateVisual();
        }
        public override void Render(DrawingContext dc)
        {
            var clip=new Rect(Bounds.Size);dc.FillRectangle(Ui.MapBack,clip);if(World==null)return;
            foreach(var m in World.Maps)
            {
                var b=Box(m);if(!clip.Intersects(b))continue;
                if(m.Image!=null)dc.DrawImage(m.Image,b);else dc.FillRectangle(Ui.Island2,b);
                if(Collision && m.Mask!=null)using(dc.PushOpacity(.56))dc.DrawImage(m.Mask,b);
                if(Edges)dc.DrawRectangle(null,new Pen(Ui.Page,1.5),b);
            }
            DrawGuide?.Invoke(dc);
            if(Routes)foreach(var m in World.Maps)
                foreach(var t in World.Maps.Where(t=>m.Links.Contains(t.Id)))
                    dc.DrawLine(new Pen(Ui.Ok,2),Box(m).Center,Box(t).Center);
            foreach(var m in World.Maps)
            {
                var b=Box(m);if(!clip.Intersects(b))continue;
                if(Doors)foreach(var p in m.Doors)dc.DrawEllipse(Ui.Gold,new Pen(Ui.Page,1.5),new(b.X+p.X*Scale,b.Y+p.Y*Scale),4,4);
                if(m==Selected)dc.DrawRectangle(null,new Pen(Ui.Gold,3),b);
                if(!Names || b.Width<44 || b.Height<27)continue;
                var text=new FormattedText(m.Title,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,Typeface.Default,12,m==Selected?Ui.Gold:Ui.Cream)
                    {MaxTextWidth=b.Width-16,MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
                dc.DrawRectangle(Ui.Head,null,new Rect(b.X+3,b.Y+3,text.Width+10,20),4,4);
                dc.DrawText(text,new Point(b.X+8,b.Y+5));
            }
            // (over the frame of the chosen map, whose sides they are)
            if(Routes)
            {
                var ink=new Pen(Brushes.DeepSkyBlue,4);
                Point Screen(Point p)=>new(p.X*Scale+Offset.X,p.Y*Scale+Offset.Y);
                foreach(var m in World.Maps)
                {
                    using(dc.PushOpacity(.3))foreach(var r in m.Bridges)dc.FillRectangle(Brushes.DeepSkyBlue,new Rect(Screen(r.TopLeft),Screen(r.BottomRight)));
                    foreach(var seam in m.Seams)dc.DrawLine(ink,Screen(seam.A),Screen(seam.B));
                }
            }
            if(ShowStories)DrawStories(dc);
            DrawLifted(dc);
        }
    }
    private static void CompositeTile(Picture pic,uint[] tile,int x,int y)
    {
        if(tile==null)return;
        for(int k=0;k<256;k++)
        {
            uint c=tile[k];if(c>>24<128)continue;
            int i=((y+k/16)*pic.Width+x+k%16)*4;
            pic.Bgra[i]=(byte)(c>>16);pic.Bgra[i+1]=(byte)(c>>8);pic.Bgra[i+2]=(byte)c;pic.Bgra[i+3]=255;
        }
    }

    internal sealed partial class ShapeWindow
    {
        internal (Picture,Picture) PreviewRegion(Continent plan,Sheet m)
        {
            int n=m.Id;
            var mask=new Picture(plan.Wide(n),plan.Tall(n));
            var image=new Picture(mask.Width*16,mask.Height*16);
            uint[] Pixels(int id)=>id>=BookMap.OwnBase?Extra[id-BookMap.OwnBase]:ArtFor(id);
            foreach(var p in plan.Cells(n))
            {
                var q=plan.Local(n,p);var mark=Output[p];
                GameEngine.Blit(image,Pixels(mark.Tile),q.X*16,q.Y*16);
                int above=mark.Cascade?.Art??(mark.Detail>=0?mark.Detail:mark.Crown);
                if(above>=0)CompositeTile(image,Pixels(above),q.X*16,q.Y*16);
                if(mark.Tile>=BookMap.OwnBase?_extraTypes.GetValueOrDefault(mark.Tile-BookMap.OwnBase)!=0:
                    mark.Tile>=0 && mark.Tile<_w._tiles.Count && _w._tiles.Types(mark.Tile).Any(v=>v is not (0 or 0x40 or 0x48 or 0x4a or 0x4b)))
                    MarkCollision(mask,q.X,q.Y);
            }
            return (image,mask);
        }
    }
    internal sealed partial class ContinentWindow
    {
        internal readonly Button Artwork=new(){Content="Inspect & paint"};
        internal OverviewPanel DraftView;
        internal Sketch Guides,NightGuides;
        private Landscape _nightSource;
        internal Landscape SketchSource;
        internal bool SketchChanged;
        private (ComboBox Axis,int Step)? _resizeDraft;
        internal Button Wider,Narrower;
        internal Button BackToPlan;
        internal async Task PreviewTerrain(MainWindow owner,Action<string> report)
        {
            if(Busy || !Generate.IsEnabled || Shown==null)return;
            Busy=true;Failure=null;
            var host=(Grid)Content;
            var settings=host.Children[0];
            settings.IsEnabled=false;
            DockPanel preview=null;
            var plan=Shown;
            ShapeWindow canvas=null;
            try
            {
                canvas=new ShapeWindow(owner,studio:true,continent:plan);
                await canvas.DrawContinent(plan,(int)_scenery.Value,report);
                var maps=Enumerable.Range(0,plan.Hubs.Length).Select(n=>new Sheet(n,plan.Name(n),
                    plan.Origin(n).X,plan.Origin(n).Y,plan.Wide(n),plan.Tall(n)){Open=WalkEdges.IsChecked==true}).ToList();
                foreach(var link in plan.Links)
                {
                    maps[link.A].Links.Add(link.B);maps[link.B].Links.Add(link.A);
                    foreach(bool forward in new[]{true,false})
                    {
                        int n=forward?link.A:link.B;
                        var pos=plan.Local(n,plan.Gate(link,forward,1,0));
                        maps[n].Doors.Add(new(pos.X+.5,pos.Y+.5));
                    }
                }
                var spread=new Spread(plan.Dark?"Dark World terrain":"Light World terrain",maps);
                ValidateLinks(spread);
                DraftView=new OverviewPanel(owner,spread,m=>Task.FromResult(canvas.PreviewRegion(plan,m)));
                var done=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                DraftView.Draft=(plan.Dark?_nightSource:SketchSource)?.Base??plan;DraftView.Prior=plan.Dark?NightGuides:Guides;DraftView.Density=(int)_scenery.Value;
                DraftView.PaintWorld.IsEnabled=true;
                if(DraftView.PaintWorld.IsEnabled)DraftView.Accept=s=>{if(plan.Dark)NightGuides=s;else Guides=s;SketchChanged=true;done.TrySetResult(true);};
                BackToPlan=new Button{Content="Back to settings",IsCancel=true};
                BackToPlan.Click+=(_,_)=>done.TrySetResult(true);
                Button ResizeButton(string label,ComboBox axis,int step)
                {
                    var b=new Button{Content=label,IsEnabled=axis.SelectedIndex+step>=0 && axis.SelectedIndex+step<axis.ItemCount};
                    ToolTip.SetTip(b,"Regenerate this draft at the new size. Painted guides stay at their tile coordinates.");
                    b.Click+=(_,_)=>{_resizeDraft=(axis,step);done.TrySetResult(true);};
                    return b;
                }
                Narrower=ResizeButton("− Column",Across,-1);
                Wider=ResizeButton("+ Column",Across,1);
                var gridTools=new StackPanel{Orientation=Orientation.Horizontal,Spacing=5,IsVisible=DraftView.PaintWorld.IsEnabled,Children={
                    new TextBlock{Text=$"Rebuild grid  {plan.Columns} × {plan.Rows}",VerticalAlignment=VerticalAlignment.Center},
                    Narrower,Wider,
                    ResizeButton("− Row",Down,-1),ResizeButton("+ Row",Down,1)}};
                var header=new DockPanel{Margin=new Thickness(12,8),Children={
                    Docked(gridTools,Dock.Right),
                    Docked(BackToPlan,Dock.Left),
                    new TextBlock{Text="World Overview   /   Terrain preview before buildings and encounters",
                        Margin=new Thickness(16,0),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap}}};
                preview=new DockPanel{Children={Docked(header,Dock.Top),DraftView}};
                settings.IsVisible=false;
                host.Children.Add(preview);
                BackToPlan.Focus();
                DraftView.Start();
                await done.Task;
            }
            catch(Exception error){Failure=error;report(error.Message);}
            finally
            {
                DraftView?.Stop();DraftView=null;BackToPlan=null;
                if(preview!=null)host.Children.Remove(preview);
                settings.IsVisible=settings.IsEnabled=true;
                canvas?.CanvasMap.Bitmap?.Dispose();canvas?.Close();Busy=false;
                Artwork.Focus();
            }
        }
    }
}
