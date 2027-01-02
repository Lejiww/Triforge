using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly ToggleButton _storyTab = new() { Content = "Story Overview", Name = "StoryTab" };
    private Control _storyView;
    internal Task StoryDatabaseTask { get; private set; } = Task.CompletedTask;
    private double _storyRail = 255, _storyInspector = 392;

    // Keep the same adjustable layout when moving among events, the NPC roster and puzzles.
    private Control StoryPanes(Control rail, Control graph, Control inspector)
    {
        rail.Width = inspector.Width = double.NaN;
        var grid = new Grid { Background = Ui.Bg, ColumnDefinitions = new ColumnDefinitions("Auto,6,*,6,Auto") };
        var left = grid.ColumnDefinitions[0];
        var right = grid.ColumnDefinitions[4];
        left.MinWidth=170; left.MaxWidth=410;
        right.MinWidth=275; right.MaxWidth=640;
        left.Width=new GridLength(_storyRail); right.Width=new GridLength(_storyInspector);
        var first = new GridSplitter { Name="StoryListSizer", Background=Ui.Line, ResizeDirection=GridResizeDirection.Columns };
        var last = new GridSplitter { Name="StoryInspectorSizer", Background=Ui.Line, ResizeDirection=GridResizeDirection.Columns };
        foreach (var grip in new[] { first,last })
        {
            grip.HorizontalAlignment=HorizontalAlignment.Stretch;
            grip.VerticalAlignment=VerticalAlignment.Stretch;
            grip.PointerEntered+=(_,_)=>grip.Background=Ui.Gold;
            grip.PointerExited+=(_,_)=>grip.Background=Ui.Line;
            ToolTip.SetTip(grip,"Drag to resize. Double-click to reset both panels.");
            grip.DoubleTapped+=(_,_)=> { left.Width=new GridLength(255);right.Width=new GridLength(392); };
        }
        foreach (var control in new Control[] { rail,first,graph,last,inspector })
        {
            Grid.SetColumn(control,grid.Children.Count);
            grid.Children.Add(control);
        }
        grid.SizeChanged+=(_,_)=>{
            var free=Math.Max(445,grid.Bounds.Width-320);
            left.MaxWidth=Math.Clamp(free*.39,170,410);
            right.MaxWidth=Math.Clamp(free*.61,275,640);
        };
        grid.DetachedFromVisualTree+=(_,_)=>{
            if(left.ActualWidth>=170) _storyRail=left.ActualWidth;
            if(right.ActualWidth>=275) _storyInspector=right.ActualWidth;
        };
        return grid;
    }
    private int _storyId;
    private int _storyScope;
    private bool? _focusStory;
    private string _storySearch = "";

    private void CloseStory()
    {
        if (_storyView != null)
        {
            _pages.Children.Remove(_storyView);
            ReleaseStoryPictures();
            _tourTargets["menu"].IsEnabled = true;
        }
        _storyView = null;
        _storyTab.IsChecked = false;
    }

    private MapNode StoryMap(string key)
    {
        if (key?.Split(':') is not [var type, var number] || !int.TryParse(number, System.Globalization.NumberStyles.HexNumber, null, out int id)) return null;
        return type switch { "map" => Find(MapKind.Field, id), "room" => Find(MapKind.Room, id), "area" => Find(MapKind.Area, id), _ => null };
    }

    internal async Task LocateStory(int id)
    {
        if (Script(id) is not { } s || StoryMap(s.Map) is not { } map) return;
        ShowEditor();
        if (map != _open) { HideGenerators(); await Open(map); ShowInTree(map); }
        if (OpenMapKey != s.Map) return;
        SetLayer(EditLayer.Events);
        if (_events.FirstOrDefault(e => e.Source is ScriptRef r && r.Id == id) is not { } ev) return;
        ChooseOnly(ev);
        OpenInspector(SideTab.Edit);
        BuildEditPanel();
        ShowMarkers();
        _mapScroll.UpdateLayout();
        var vp = _mapScroll.Viewport;
        if (_map.TranslatePoint(new Point(ev.X * _map.Scale, ev.Y * _map.Scale), _mapScroll) is { } pt)
            _mapScroll.Offset += new Vector(pt.X - vp.Width / 2, pt.Y - vp.Height / 2);
        _storyId = id;
    }

    // Graph keys only. Positive IDs are map events. Negative IDs project common
    // events without inventing map locations or changing their stored IDs.
    internal List<ScriptEvent> StoryNodes() => _book.Events.Concat(_book.Common.Select(c => new ScriptEvent
    {
        Id = -c.Id, Name = c.Name, Map = "Common",
        Pages = new() { new EventPage
        {
            Trigger = c.Trigger, Scene = c.Scene, Commands = c.Commands,
            Switch1 = c.Trigger is EventTrigger.Autorun or EventTrigger.Parallel ? c.Switch : 0
        } }
    })).ToList();

    private static string StoryKey(int id) => id < 0 ? $"C{-id}" : $"#{id}";
    private static int StoryCall(EventCommand c) => c.Op switch
    {
        "common" when c.Arg(0) > 0 => -c.Arg(0),
        "callevent" when c.Arg(0) > 0 => c.Arg(0),
        _ => 0
    };

    private async Task EditStory(int id)
    {
        if (id < 0)
        {
            await EditCommonEvents(this, -id);
            ShowStory(id);
            return;
        }
        await LocateStory(id);
        if (_chosenEvent?.Source is ScriptRef r && r.Id == id && _storyView == null)
        {
            await EditEvent(_chosenEvent);
            ShowStory(id);
        }
    }

    // Explicit calls append a real command. Never rewrite an existing branch or create recursion.
    internal bool LinkStory(int from, int to, int pageIndex)
    {
        var nodes = StoryNodes().ToDictionary(e => e.Id);
        if (!nodes.TryGetValue(from, out var source) || !nodes.TryGetValue(to, out var target) ||
            target.Pages.Count == 0 || target.Pages.Any(p => p.Trigger == EventTrigger.Scene) ||
            (uint)pageIndex >= source.Pages.Count || source.Pages[pageIndex].Trigger == EventTrigger.Scene) return false;
        var commands = source.Pages[pageIndex].Commands;
        if (commands.Any(c => StoryCall(c) == to)) return false;
        var pending = new Stack<int>();
        var seen = new HashSet<int>();
        pending.Push(to);
        while (pending.TryPop(out var id))
        {
            if (id == from) return false;
            if (!seen.Add(id) || !nodes.TryGetValue(id, out var current)) continue;
            foreach (var command in current.Pages.SelectMany(p => p.Commands))
            {
                int next = StoryCall(command);
                if (next != 0) pending.Push(next);
            }
        }
        var step = Begin("Connect story events", new[] { "book" }, MapNode.None);
        commands.Add(to < 0 ? new EventCommand("common", null, -to) : new EventCommand("callevent", null, to, 0));
        End(step);
        return true;
    }

    internal void ShowStory(int id, bool puzzles = false)
    {
        if (_npcStudio && !puzzles && id != 0 && StoryNodes().FirstOrDefault(e => e.Id == id) is { } asked && NpcRole(asked) == null) _npcStudio = false;
        if (!LegacyStoryEnabled && !puzzles && !_npcStudio) { ShowCampaign(3,id); return; }
        if (_openPicture == null || _painting || _picking || _committingPaint || PaintingOnMap || Shapes != null)
        {
            _storyTab.IsChecked = false;
            _state.Text = "Finish the current map tool before opening Story Overview.";
            return;
        }
        ShowEditor();
        _inspector?.Close();
        _pages.Children[0].IsVisible = _mapTools.IsVisible = false;
        _editorTab.IsChecked = false;
        _storyTab.IsChecked = true;
        _tourTargets["menu"].IsEnabled = false;
        if (puzzles) { BuildRoomPuzzles(); return; }
        var events = StoryNodes();
        ScriptEvent Node(int key) => events.FirstOrDefault(e => e.Id == key);
        var edges = StoryEdges();
        if (Node(id) is { Id: >0 } named && StoryMap(named.Map)!=null) _storyMap=named.Map;
        if (StoryMap(_storyMap)==null) _storyMap=OpenMapKey;
        if (id<0) _storyRange=2;
        _storyPins.RemoveWhere(k=>StoryMap(k)==null);
        if (_storyRange==1) _storyPins.Add(_storyMap);
        _storyId=(Node(id) ?? events.FirstOrDefault(s=>s.Map==_storyMap) ?? (_storyRange==2?events.FirstOrDefault():null))?.Id ?? 0;
        var roles = new[] { "All NPCs", "Villager", "Shopkeeper", "Innkeeper" };
        var npcs = events.Where(e => NpcRole(e) != null).ToList();
        if (_npcStudio && !npcs.Any(e => e.Id == _storyId)) _storyId = npcs.FirstOrDefault()?.Id ?? 0;
        var left = new StackPanel { Spacing = 6 };
        var info = new StackPanel { Spacing = 10, Margin = new Thickness(12) };
        var list = new StackPanel { Spacing = 4 };
        var listScroll=new ScrollViewer { Content=list };
        var summary=new TextBlock { Name="StoryTotals",Foreground=Ui.Gold,FontSize=13,TextWrapping=TextWrapping.Wrap };
        var references=new StackPanel { Spacing=4 };
        GameIndex game=null;
        GameEntry currentEntry=null;
        EventCommand pendingGuard=null;
        int gamePage=0;
        int? linkedEvent=null;
        var linkedGame=new List<(GameEntry entry,string why)>();
        string indexStatus="Reading the game's maps…";
        ILookup<string,GameEntry> byMap=null;
        var finder = new TextBox { Name="StorySearch", Text = _npcStudio ? _npcSearch : _storySearch, PlaceholderText = _npcStudio ? "Find a person or home" : "Find a name, place, ID or line" };
        var bar = new WrapPanel { Margin = new Thickness(4) };
        var graph = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var focus = new CheckBox { Name = "StoryFocus", Content = "Focus links", IsChecked = _focusStory ?? false, Margin = new Thickness(5) };
        var notice = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Ui.Muted, Margin = new Thickness(10, 5) };
        int? connecting = null;
        int page = 0;
        var confirm = new Button { Name = "StoryAppend", Content = "Append call", Classes = { "gold" } };
        var stop = new Button { Name="StoryStop", Content = "Cancel" };
        var unlock=new Button { Name="StoryGate",Content="Enable page after",Classes={"gold"} };
        var destinationPage=new ComboBox { Name="StoryTargetPage",VerticalAlignment=VerticalAlignment.Center };
        var add = new Button { Name="StoryAdd",Content=_npcStudio?"+ Villager":"+ Event",Margin=new Thickness(3) };
        static Button ActionButton(string label, Action action)
        {
            var b = new Button { Content = label, Margin = new Thickness(3) };
            b.Click += (_, _) => action();
            return b;
        }
        var scope = new ComboBox { Name = "StoryScope", ItemsSource = _npcStudio ? roles : new[] { "Scripts & game", "Game scenes", "Common events", "Map scripts", "Story & quests", "All game entries" }.Concat(GameGroups).ToArray(), SelectedIndex = _npcStudio ? _npcRole : _storyScope, HorizontalAlignment = HorizontalAlignment.Stretch };
        var resultCount = new TextBlock { Name = "StoryListCount", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, FontSize = 13 };
        var reset = ActionButton("Clear list filters", () =>
        {
            scope.SelectedIndex = 0;
            finder.Text = "";
        });
        reset.Name = "StoryResetFilters";
        var graphCount = new TextBlock { Name = "StoryGraphCount", Foreground = Ui.Cream, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 2) };
        var showAll = ActionButton("Show all", () => focus.IsChecked = false);
        showAll.Name = "StoryShowAll";
        ToolTip.SetTip(focus, "Limit the graph to the selected event and its direct connections. Search only filters the list.");
        var visibleNpcs = new List<ScriptEvent>();
        var voices = ActionButton("Give voices", () => VillageVoices(visibleNpcs));
        voices.Name = "VoiceBatch";
        var mapStatus = new TextBlock { Foreground=Ui.Muted, Margin=new Thickness(8,4), FontSize=12,
            TextTrimming=TextTrimming.CharacterEllipsis, VerticalAlignment=VerticalAlignment.Center };
        StorySurface mapView=null;
        var scrollInfo = new ScrollViewer { Width=404, Content=info };
        var maps = StoryMaps(Maps).DistinctBy(StoryAddress).ToList();
        var mapName = new Button { Margin=new Thickness(3) };
        mapName.Name="StoryChooseMap";
        mapName.HorizontalAlignment=HorizontalAlignment.Stretch;
        mapName.HorizontalContentAlignment=HorizontalAlignment.Left;
        var mapLabel = new TextBlock { TextTrimming=TextTrimming.CharacterEllipsis, Foreground=Ui.Gold };
        mapName.Content=mapLabel;
        var mapRange = new ComboBox { Name="StoryMapRange", ItemsSource=new[]{"This map","Selected maps","Whole world"},
            SelectedIndex=_storyRange, HorizontalAlignment=HorizontalAlignment.Stretch };
        var mapPanel = new DockPanel { Background=Ui.Page };
        var stage = new Grid { RowDefinitions=new RowDefinitions("5*,6,4*") };
        var divider = new GridSplitter { Background=Ui.Line, ResizeDirection=GridResizeDirection.Rows,
            HorizontalAlignment=HorizontalAlignment.Stretch, VerticalAlignment=VerticalAlignment.Stretch };
        var split = new ComboBox { Name="StoryLayout", ItemsSource=new[]{"Map + links","Map only","Links only","Story + map","Story only"},
            SelectedIndex=_storyLayout, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(3) };
        mapView=new StorySurface(this,Pick,(at,things)=>InspectTile(at,things),text=>mapStatus.Text=text,DropOnMap);
        void Layout()
        {
            _storyLayout=split.SelectedIndex;
            mapPanel.IsVisible=_storyLayout is not (2 or 4);
            graph.IsVisible=_storyLayout!=1;
            divider.IsVisible=_storyLayout is 0 or 3;
            stage.RowDefinitions[0].Height=new GridLength(_storyLayout is 2 or 4 ? 0 : _storyLayout==3 ? 3 : 5,GridUnitType.Star);
            stage.RowDefinitions[1].Height=new GridLength(divider.IsVisible?6:0);
            stage.RowDefinitions[2].Height=new GridLength(_storyLayout==1 ? 0 : _storyLayout==3 ? 7 : 4,GridUnitType.Star);
        }
        if (!_npcStudio)
        {
            Grid.SetRow(divider,1);
            Grid.SetRow(graph,2);
            stage.Children.Add(mapPanel); stage.Children.Add(divider); stage.Children.Add(graph);
            split.SelectionChanged+=(_,_)=>{ Layout(); DrawGraph(); };
            Layout();
        }
        bool InRange(ScriptEvent e) => _npcStudio || connecting!=null || _storyRange==2 ||
            (_storyRange==1 ? _storyPins.Contains(e.Map) : e.Map==_storyMap);
        bool InGameRange(GameEntry e) => _storyRange==2 || e.Node!=null &&
            (_storyRange==1 ? _storyPins.Contains(e.Key) : e.Key==_storyMap);
        async Task Index()
        {
            var active=_storyView;
            var back=_returnToGame;
            _returnToGame=null;
            try
            {
                var result=await (StoryIndexTask=ReadStoryIndex(maps));
                if (active!=_storyView) return;
                game=result;
                _storyContext=result;
                byMap=game.Entries.Where(e=>e.Node!=null).ToLookup(e=>e.Key);
                indexStatus=game.Errors.Count>0 ? $"{game.Errors.Count} maps could not be read." : "";
                ToolTip.SetTip(summary,game.Errors.Count>0 ? string.Join("\n",game.Errors) :
                    $"{game.Maps} maps. Game entries include objects, rules and shared text. Only scripts have command pages.");
            }
            catch (Exception ex)
            {
                if (active!=_storyView) return;
                indexStatus="Game index unavailable · "+ex.Message;
            }
            if (active!=_storyView) return;
            summary.Text=$"{events.Count} scripts"+(game==null ? "" : $" · {game.Entries.Count:N0} game entries");
            if (back!=null && game!=null && game.Entries.FirstOrDefault(e=>e.Key==back.Key && e.Group==back.Group &&
                e.Mark?.Kind==back.Mark?.Kind && e.Mark?.Px==back.Mark?.Px && e.Mark?.Py==back.Mark?.Py &&
                e.Sprite==back.Sprite && e.Rule==back.Rule && e.Slot==back.Slot && (e.Title==back.Title ||
                e.Group==GameGroup.Text && e.Words.SequenceEqual(back.Words))) is {} restored)
                SelectGame(restored);
            else Filter();
            DrawGraph();
        }
        void ClearGame()
        {
            currentEntry=null;
            _=mapView.Highlight(null);
        }
        void MapHeader()
        {
            var n=StoryMap(_storyMap);
            mapLabel.Text=$"▾  {n?.Name ?? _storyMap}  ·  {_storyMap}";
            ToolTip.SetTip(mapName,$"{n?.Path} · Choose a different map or select several maps");
            if (n!=null) mapView.ShowMap(n,currentEntry==null ? _storyId : 0);
            if (connecting==null) add.IsEnabled=StoryWritable(n);
        }
        void ChangeMap(string key)
        {
            if (StoryMap(key)==null) return;
            ClearGame(); gamePage=0; listScroll.Offset=default;
            _storyMap=key;
            if (_storyRange==1) _storyPins.Add(key);
            if (connecting!=null)
            {
                confirm.Tag=null;
                confirm.IsVisible=unlock.IsVisible=destinationPage.IsVisible=false;
                notice.Text="Choose a target event on this map or in the list.";
            }
            if (connecting==null && _storyRange==0)
                _storyId=events.FirstOrDefault(e=>e.Map==key)?.Id ?? 0;
            MapHeader();
            Filter(); Inspect(); DrawGraph();
        }
        var chooser = new Flyout();
        mapName.Flyout=chooser;
        var findMap = new TextBox { Name="StoryMapSearch", PlaceholderText="Find by place, folder or ID" };
        var choices = new StackPanel { Spacing=3 };
        var pins = new TextBlock { Foreground=Ui.Muted, VerticalAlignment=VerticalAlignment.Center };
        var selectedMaps = ActionButton("Show selected",()=>
        {
            if (_storyPins.Count==0) return;
            chooser.Hide();
            string target=_storyPins.Contains(_storyMap)?_storyMap:_storyPins.First();
            mapRange.SelectedIndex=1;
            ChangeMap(target);
        });
        void CountPins()
        {
            pins.Text=$"{_storyPins.Count} selected";
            selectedMaps.IsEnabled=_storyPins.Count>0;
        }
        var countByMap=events.Where(e=>e.Id>0).ToLookup(e=>e.Map);
        void Browse()
        {
            choices.Children.Clear();
            string q=findMap.Text?.Trim() ?? "";
            foreach (var m in maps.Where(m=>$"{m.Path} {StoryAddress(m)}".Contains(q,StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(m=>_storyPins.Contains(StoryAddress(m))).ThenByDescending(m=>countByMap.Contains(StoryAddress(m))))
            {
                string key=StoryAddress(m);
                var check=new CheckBox { IsChecked=_storyPins.Contains(key), Name="PinMap"+key.Replace(":","") };
                ToolTip.SetTip(check,"Include in Selected maps");
                check.IsCheckedChanged+=(_,_)=>{
                    if(check.IsChecked==true) _storyPins.Add(key); else _storyPins.Remove(key);
                    CountPins();
                };
                var go=ActionButton("",()=>{ chooser.Hide(); ChangeMap(key); });
                go.Name="GoMap"+key.Replace(":","");
                go.HorizontalAlignment=HorizontalAlignment.Stretch;
                go.HorizontalContentAlignment=HorizontalAlignment.Left;
                go.Background=key==_storyMap?Ui.Sel:Ui.Island;
                go.Content=new TextBlock { Text=$"{m.Path}  ·  {key}  ·  {countByMap[key].Count()} scripts · {byMap?[key].Count()??0} game entries", TextWrapping=TextWrapping.Wrap, FontSize=13 };
                choices.Children.Add(new DockPanel { Children={Docked(check,Dock.Left),go} });
            }
            if (choices.Children.Count==0) choices.Children.Add(Wrap("No matching maps."));
            CountPins();
        }
        var pickTools=new WrapPanel { Children={selectedMaps,ActionButton("Clear",()=>{ _storyPins.Clear(); Browse(); }),pins} };
        var choosePanel=new StackPanel { Width=385,Spacing=6,Children={findMap,pickTools,new ScrollViewer { Content=choices,MaxHeight=340 }} };
        chooser.Content=choosePanel;
        findMap.TextChanged+=(_,_)=>Browse();
        chooser.Opening+=(_,_)=>{ findMap.Text=""; Browse(); };
        chooser.Closed+=(_,_)=>{
            if (_storyView==null || _storyRange!=1) return;
            if (_storyPins.Count==0) mapRange.SelectedIndex=0;
            else if (!_storyPins.Contains(_storyMap)) ChangeMap(_storyPins.First());
            else { Filter(); DrawGraph(); }
        };
        mapRange.SelectionChanged+=(_,_)=>{
            if (mapRange.SelectedIndex<0) return;
            _storyRange=mapRange.SelectedIndex;
            gamePage=0; listScroll.Offset=default;
            if (currentEntry!=null && !InGameRange(currentEntry)) ClearGame();
            if (_storyRange==1 && _storyPins.Count==0) { _storyPins.Add(_storyMap); chooser.ShowAt(mapName); }
            if (_storyRange==1 && !_storyPins.Contains(_storyMap)) { ChangeMap(_storyPins.First()); return; }
            if (connecting==null && Node(_storyId) is {} ev && !InRange(ev))
                _storyId=events.FirstOrDefault(InRange)?.Id??0;
            MapHeader(); Filter(); Inspect(); DrawGraph();
        };
        var objects = new CheckBox { Name="StoryObjects", Content="Objects", IsChecked=_showStoryObjects, Margin=new Thickness(4) };
        ToolTip.SetTip(objects,"Green for sprites, gold for chests and secrets, blue for ways through, red for story gates.");
        objects.IsCheckedChanged+=(_,_)=>{ _showStoryObjects=objects.IsChecked==true; mapView.InvalidateVisual(); };
        var inventory = ActionButton("On map",()=>InspectTile(null,mapView.Objects));
        inventory.Name="StoryInventory";
        ToolTip.SetTip(inventory,"List the characters, objects and exits on this map.");
        var fitMap=ActionButton("Fit",mapView.FitMap);
        var controls=new WrapPanel { Children={inventory,objects,fitMap} };
        var mapHeading=new DockPanel { Children={Docked(controls,Dock.Right),mapName} };
        mapPanel.Children.Add(Docked(mapStatus,Dock.Bottom));
        mapPanel.Children.Add(mapView);
        void InspectTile(PixelPoint? at,List<MapEvent> things)
        {
            if (connecting!=null || !mapView.Ready) return;
            info.Children.Clear();
            scrollInfo.Offset=default;
            var n=StoryMap(_storyMap);
            info.Children.Add(Wrap($"{n?.Path} · {_storyMap}"));
            if (at is {} t)
            {
                info.Children.Add(Wrap($"Tile {t.X}, {t.Y}"));
                if (mapView.Writable) info.Children.Add(ActionButton("+ Event here",()=>DropOnMap(0,t)));
            }
            foreach (var ev in events.Where(e=>e.Map==_storyMap && (at==null || e.X==at.Value.X && e.Y==at.Value.Y)))
                info.Children.Add(ActionButton($"{StoryKey(ev.Id)}  {EventTitle(ev)}  ({ev.X}, {ev.Y})",()=>Pick(ev.Id)));
            if (at is {} tile && byMap!=null)
                foreach (var entry in byMap[_storyMap].Where(e=>e.Mark!=null && e.Mark.X==tile.X && e.Mark.Y==tile.Y))
                    info.Children.Add(GameAction("Inspect · "+entry.Title+entry.Steps,()=>SelectGame(entry)));
            foreach (var group in things.GroupBy(o=>o.Kind))
            {
                info.Children.Add(new TextBlock { Text=$"{group.Key}  ·  {group.Count()}",Foreground=Ui.Gold });
                foreach (var thing in group)
                {
                    var button=ActionButton("",()=>{ mapView.Reveal(thing.X,thing.Y); InspectTile(new PixelPoint(thing.X,thing.Y),
                        mapView.Objects.Where(m=>m.X==thing.X && m.Y==thing.Y).ToList()); });
                    button.Content=Wrap($"{thing.Title}  ·  {thing.X}, {thing.Y}");
                    button.HorizontalAlignment=HorizontalAlignment.Stretch;
                    ToolTip.SetTip(button,thing.Detail);
                    info.Children.Add(button);
                    if (at!=null)
                    {
                        info.Children.Add(Wrap(thing.Detail));
                        if (thing.Leads && Find(thing.ToKind,thing.To) is {} dest)
                            info.Children.Add(ActionButton("Go to "+dest.Name,()=>ChangeMap(StoryAddress(dest))));
                    }
                }
            }
            if (at!=null) info.Children.Add(ActionButton("All map objects",()=>InspectTile(null,mapView.Objects)));
            if (_storyId!=0) info.Children.Add(ActionButton("Back to event",Inspect));
        }

        void DropOnMap(int key,PixelPoint tile)
        {
            if (connecting!=null || _storyDraft!=null || !mapView.Writable) return;
            if (key==0)
            {
                var guard=pendingGuard;
                var draft=new ScriptEvent { Name="New event",Map=_storyMap,X=tile.X,Y=tile.Y };
                if (guard!=null) draft.Pages[0].Commands.Add(EventCommand.Say(""));
                StopLink();
                StoryForm(draft,true,guard);
                return;
            }
            if (Script(key) is not {} moving) return;
            string where=_storyMap;
            void CommitMove()
            {
                if (_storyView!=null && _storyDraft==null && ReferenceEquals(Script(key),moving) &&
                    MoveStoryEvent(key,where,tile)) _=RefreshBook(key);
            }
            if (moving.Map!=where && moving.Pages.Any(p=>!string.IsNullOrEmpty(p.SelfSwitch) || p.Commands.Any(c=>c.Op=="selfswitch")))
            {
                info.Children.Clear();
                info.Children.Add(Wrap($"Move {EventTitle(moving)} to {StoryMap(where).Name} ({tile.X}, {tile.Y})?"));
                info.Children.Add(Wrap("Self switches in existing saves belong to the old map. This event will start with fresh self switches on the new map."));
                info.Children.Add(ActionButton("Move event",CommitMove));
                info.Children.Add(ActionButton("Cancel",Inspect));
                scrollInfo.Offset=default;
                return;
            }
            CommitMove();
        }
        async Task RefreshBook(int key)
        {
            var active=_storyView;
            active.IsEnabled=false;
            try { if (_open!=null) await LoadEvents(_open); }
            finally
            {
                if (_storyView==active) ShowStory(key);
            }
        }
        void Visit(string key)
        {
            if (StoryMap(key)==null) return;
            if (scope.SelectedIndex>=4) scope.SelectedIndex=0;
            finder.Text="";
            mapRange.SelectedIndex=0;
            ChangeMap(key);
        }
        async Task Database(string category,int id)
        {
            if (!StoryDatabaseTask.IsCompleted) return;
            var active=_storyView;
            active.IsEnabled=false;
            try { await EditDatabase(category,id); }
            finally { if (active==_storyView) active.IsEnabled=true; }
            if (active!=_storyView) return;
            if (_open!=null) await LoadEvents(_open);
            if (_storyView==active) { _returnToGame=currentEntry; ShowStory(0); }
        }
        void SelectGame(GameEntry e)
        {
            if (connecting!=null || _storyDraft!=null) return;
            if (mapView.Creating) StopLink();
            if (e.Node!=null)
            {
                _storyMap=e.Key;
                if (_storyRange==1) _storyPins.Add(_storyMap);
            }
            else if (_storyRange!=2) mapRange.SelectedIndex=2;
            currentEntry=e;
            _storyId=0;
            MapHeader();
            _=mapView.Highlight(e);
            Filter(); Inspect(); DrawGraph();
        }
        void BeginPlacement(EventCommand condition)
        {
            if (_storyLayout is 2 or 4) split.SelectedIndex=_storyLayout==4?3:0;
            pendingGuard=condition;
            mapView.Creating=true;
            add.Content="Placing…";
            stop.IsVisible=true;
            notice.Text=condition==null ? "Click a tile to draft a new event. Apply to keep it or press Esc to cancel placement." :
                "Choose a map and click a free tile. "+EventCommands.Describe(condition,_book);
        }
        void GameList(int scripts,int total)
        {
            const int size=24;
            references.Children.Clear();
            if (connecting!=null) return;
            if (game!=null && currentEntry==null && Node(_storyId) is {} chosen)
            {
                if (linkedEvent!=chosen.Id)
                {
                    linkedEvent=chosen.Id;
                    linkedGame=game.Entries.Select(e=>(entry:e,why:GameRelation(e,chosen))).Where(t=>t.why!=null).ToList();
                }
                foreach (var (e,why) in linkedGame)
                    references.Children.Add(GameAction($"{why} · {e.Title} · {e.Node?.Name??"Global"}",()=>SelectGame(e)));
            }
            if (indexStatus.Length>0) list.Children.Add(Wrap(indexStatus));
            if (game==null) return;
            if (_storyScope is >=1 and <=3)
            {
                if (scripts==0) list.Children.Add(Wrap("No scripts match. Try Scripts & game."));
                return;
            }
            var terms=_storySearch.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            var items=game.Entries.Where(e=>InGameRange(e) && (_storyScope==4 ? e.Quest : _storyScope<6 || (int)e.Group==_storyScope-6) &&
                terms.All(t=>e.Search.Contains(t,StringComparison.OrdinalIgnoreCase))).ToList();
            int count=items.Count;
            gamePage=Math.Clamp(gamePage,0,Math.Max(0,(count-1)/size));
            resultCount.Text=(_storyScope<=4 ? resultCount.Text+" · " : "")+$"{count:N0} "+(count==1?"game entry":"game entries");
            if (count==0)
            {
                if (scripts==0) list.Children.Add(Wrap(total==0 && terms.Length==0 && _storyScope==0 ?
                    "Click a tile to add a script, or choose another map." : "No matches here. Clear filters or try Whole world."));
                return;
            }
            if (count>size)
            {
                var prev=GameAction("‹",()=>{gamePage--;Filter();listScroll.Offset=default;},"GamePrevious");
                var next=GameAction("›",()=>{gamePage++;Filter();listScroll.Offset=default;},"GameNext");
                prev.IsEnabled=gamePage>0;
                next.IsEnabled=(gamePage+1)*size<count;
                list.Children.Add(new WrapPanel { Children={prev, new TextBlock { Text=$" {gamePage*size+1}–{Math.Min(count,(gamePage+1)*size)} / {count} ",VerticalAlignment=VerticalAlignment.Center },next} });
            }
            foreach (var group in items.Skip(gamePage*size).Take(size).GroupBy(e=>e.Group))
            {
                list.Children.Add(new TextBlock { Text=GameGroups[(int)group.Key], Foreground=Ui.Gold,FontSize=13,Margin=new Thickness(2,7,0,1) });
                foreach (var entry in group)
                {
                    var row=ActionButton("",()=>SelectGame(entry));
                    row.Name="GameEntry"+list.Children.Count;
                    row.Tag=entry;
                    row.Content=GameRow(entry);
                    row.HorizontalAlignment=HorizontalAlignment.Stretch;
                    row.Background=entry==currentEntry ? Ui.Sel : Ui.Island;
                    ToolTip.SetTip(row,entry.Place+entry.Steps);
                    list.Children.Add(row);
                }
            }
        }
        void Filter()
        {
            list.Children.Clear();
            reset.IsVisible = scope.SelectedIndex > 0 || !string.IsNullOrWhiteSpace(finder.Text);
            if (_npcStudio)
            {
                var matches = npcs.Where(e => (_npcRole == 0 || roles[_npcRole] == NpcRole(e)) &&
                    $"{e.Name} {NpcRole(e)} {NpcHome(e)} {VoiceOf(e)?.Name} {e.Map} #{e.Id}".Contains(_npcSearch, StringComparison.OrdinalIgnoreCase)).ToList();
                visibleNpcs = matches;
                resultCount.Text = $"Roster · {matches.Count} of {npcs.Count}";
                Inspect();
                voices.IsEnabled = matches.Any(UntouchedResident);
                voices.Content = $"Give voices ({matches.Count(UntouchedResident)})";
                ToolTip.SetTip(voices, "Preview names and lines for visible residents who still have default dialogue and names.");
                graph.Content = NpcRoster(matches, Pick);
                foreach (var npc in matches)
                {
                    var row = ActionButton("", () => Pick(npc.Id));
                    row.Content = EventRow(npc, $"#{npc.Id}  {(npc.Name == "Resident" ? NpcHome(npc) : npc.Name)}");
                    row.HorizontalAlignment = HorizontalAlignment.Stretch;
                    row.Background = npc.Id == _storyId ? Ui.Sel : Ui.Island;
                    list.Children.Add(row);
                }
                return;
            }
            foreach (var ev in events.Where(e => (_storyScope<=4 || connecting!=null) && InRange(e) && StoryMatches(e,_storySearch)))
            {
                if (_storyScope == 1 && !ev.Pages.Any(p => p.Trigger == EventTrigger.Scene) ||
                    _storyScope == 2 && ev.Id > 0 || _storyScope == 3 && ev.Id < 0) continue;
                var row = ActionButton("", () => Pick(ev.Id));
                row.Content = EventRow(ev,$"{StoryKey(ev.Id)}  {EventTitle(ev)}");
                row.Name = $"StoryEvent{ev.Id}";
                row.HorizontalAlignment = HorizontalAlignment.Stretch;
                row.Background = ev.Id == _storyId ? Ui.Sel : Ui.Island;
                ToolTip.SetTip(row,StoryPlace(ev));
                list.Children.Add(row);
            }
            int total=events.Count(InRange);
            resultCount.Text = connecting!=null ? $"Choose a target · {list.Children.Count} across all maps" :
                $"{list.Children.Count} of {total} {(total==1?"script":"scripts")}" + (_storyRange==1?$" · {_storyPins.Count} maps":"");
            GameList(list.Children.Count,total);
        }
        void Inspect()
        {
            info.Children.Clear();
            if (_npcStudio && visibleNpcs.Count == 0)
            {
                info.Children.Add(Wrap(npcs.Count > 0 ? "Clear the filters or search for another person." : "Choose + Villager or + Shopkeeper and click a tile on the map."));
                return;
            }
            if (_npcStudio && !visibleNpcs.Any(e => e.Id == _storyId))
            {
                info.Children.Add(Wrap("The selected person is outside this filter. Select a visible person or clear the filters."));
                return;
            }
            scrollInfo.Offset=default;
            if (!_npcStudio && currentEntry!=null)
            {
                InspectGame(currentEntry,info,events,(key,id)=>StoryDatabaseTask=Database(key,id),Visit,BeginPlacement);
                info.Children.Add(GameAction("Back to scripts",()=>{ scope.SelectedIndex=0; Pick(events.FirstOrDefault(s=>s.Map==_storyMap)?.Id??0); }));
                return;
            }
            var s = Node(_storyId);
            var inspector = StoryInspector(s, edges, Pick, () => _ = EditStory(s.Id), () => _ = LocateStory(s.Id));
            info.Children.Add(inspector);
            if (!_npcStudio) info.Children.Add(references);
            if (s == null) return;
            if (!_npcStudio)
            {
                var next=ActionButton("Continue on another map…",()=>NewStoryScene(s.Map,s.Id));
                next.Name="StoryContinue"; info.Children.Add(next);
            }
            if (_npcStudio) info.Children.Insert(0, Wrap($"{NpcRole(s)}  /  {NpcHome(s)}"));
            var extra = new WrapPanel();
            if (s.Id > 0 && s.Map?.StartsWith("room:") == false)
                extra.Children.Add(ActionButton("Show in world", () => { if (!ShowStoryOnWorld(s.Id)) ShowStory(s.Id); }));
            if (!_npcStudio && s.Pages.Count>0 && events.Count>1)
            {
                var pages = new ComboBox { ItemsSource = Enumerable.Range(1, s.Pages.Count).Select(n => $"Page {n}").ToArray(), SelectedIndex = 0 };
                var connect = ActionButton("Connect…", () => StartLink(s.Id,pages.SelectedIndex));
                pages.IsVisible=s.Pages.Count>1;
                connect.Name = "StoryConnect";
                extra.Children.Add(pages);
                extra.Children.Add(connect);
            }
            info.Children.Add(new Expander { Name="StoryConnections",Header="Connect scenes / world location",Content=extra });
            if (s.Id > 0 && StoryMap(s.Map) == null) info.Children.Insert(0, Wrap("Map unavailable. Check the event location."));
        }
        void StartLink(int from,int pageIndex)
        {
            if (Node(from) is not {} source || (uint)pageIndex>=source.Pages.Count) return;
            if (_storyScope!=0) scope.SelectedIndex=0;
            if (_storySearch!="") { finder.Text=""; _storySearch=""; }
            connecting=from;
            if (_storyLayout>=3) split.SelectedIndex=0;
            _storyId=from;
            page=pageIndex;
            mapView.Creating=false;
            add.Content="+ Event";
            add.IsEnabled=false;
            confirm.IsVisible=unlock.IsVisible=destinationPage.IsVisible=false;
            stop.IsVisible=true;
            notice.Text=$"From {EventTitle(source)} · page {page+1}. Choose a target on any map.";
            Filter(); DrawGraph();
        }
        void Wire(int from,int to)
        {
            if (connecting==null) { StartLink(from,0); Inspect(); }
            if (connecting!=null) Pick(to);
        }
        void Review()
        {
            if (connecting is not int from || Node(from) is not {} source ||
                confirm.Tag is not int target || Node(target) is not {} dest) return;
            int index=destinationPage.SelectedIndex;
            bool scene=source.Pages[page].Trigger==EventTrigger.Scene;
            string error=StoryGateProblem(source,page,dest,index);
            confirm.IsVisible=!scene && !FixedScene(dest) && dest.Pages.Count>0;
            unlock.IsVisible=error==null;
            destinationPage.IsVisible=dest.Pages.Count>1 && !FixedScene(dest);
            notice.Text=$"{EventTitle(source)} (p{page+1}) → {EventTitle(dest)} · {StoryPlace(dest)}\n"+
                (confirm.IsVisible?"Call runs the active commands here. ":"")+
                (error??$"Enable adds a saved switch. Page {index+1} can then run there when its other conditions match.");
        }
        void Pick(int target)
        {
            if (connecting is int from)
            {
                confirm.IsVisible=unlock.IsVisible=destinationPage.IsVisible=false;
                if (target==from || Node(target) is not {} dest)
                { confirm.Tag=null; notice.Text="Choose a different event."; return; }
                confirm.Tag=target;
                destinationPage.ItemsSource=Enumerable.Range(1,dest.Pages.Count).Select(n=>$"Page {n}").ToArray();
                destinationPage.SelectedIndex=0;
                if (target>0 && StoryMap(dest.Map)!=null)
                {
                    _storyMap=dest.Map;
                    if (_storyRange==1) _storyPins.Add(_storyMap);
                    MapHeader();
                    mapView.Selected=target;
                    mapView.InvalidateVisual();
                }
                HighlightStoryNode(graph.Content as Control,target);
                Review();
                return;
            }
            if (_npcStudio && !visibleNpcs.Any(e => e.Id == target))
            {
                _npcStudio = false;
                ShowStory(target);
                return;
            }
            bool redraw=currentEntry!=null;
            ClearGame();
            if (!_npcStudio && _storyScope>4) scope.SelectedIndex=0;
            if (!_npcStudio && Node(target) is {} picked)
            {
                redraw|=!InRange(picked);
                if (target<0 && _storyRange!=2) mapRange.SelectedIndex=2;
                else if (target>0 && StoryMap(picked.Map)!=null)
                {
                    _storyMap=picked.Map;
                    if (_storyRange==1) _storyPins.Add(_storyMap);
                }
            }
            _storyId = target;
            if (!_npcStudio) MapHeader();
            Filter();
            if (!_npcStudio) Inspect();
            if (!_npcStudio && (redraw || focus.IsChecked == true || _storyLayout>=3)) DrawGraph();
            else HighlightStoryNode(graph.Content as Control, target);
        }
        const string help = "Drag + Event onto a tile to create · Drag a pin or card to move · Drag card to card to connect";
        void StopLink()
        {
            pendingGuard=null;
            bool wasConnecting=connecting!=null;
            connecting=null;
            confirm.Tag=null;
            mapView.Creating=false;
            if (!_npcStudio)
            {
                add.Content="+ Event";
                add.IsEnabled=StoryWritable(StoryMap(_storyMap));
            }
            if (wasConnecting)
            {
                if (Node(_storyId) is { Id: >0 } current) _storyMap=current.Map;
                Pick(_storyId);
            }
            if (wasConnecting) { DrawGraph(); Inspect(); }
            stop.IsVisible=confirm.IsVisible=unlock.IsVisible=destinationPage.IsVisible=false;
            notice.Text=_npcStudio?"Select a person to inspect their home and actions. Edit to change dialogue or stock.":help;
        }
        void Place(int kind = -1)
        {
            ShowEditor();
            SetLayer(EditLayer.Events);
            _placing = new PlaceBrush(PlaceKind.Script, kind, "Story event");
            SetTool(PaintTool.Pencil);
            _state.Text = kind switch { -2 => "Click a tile to place a villager.", -3 => "Click a tile to place a shopkeeper.", _ => "Click a tile to place a story event." };
        }
        async Task History(bool undo)
        {
            await UndoStep(undo);
            if (_storyView != null) ShowStory(_storyId);
        }
        left.Children.Add(new TextBlock { Text = _npcStudio ? $"NPC Studio  ({npcs.Count})" : "Story Overview", Classes = { "title" }, FontSize = 16 });
        if (!_npcStudio) { left.Children.Add(summary); left.Children.Add(mapRange); }
        left.Children.Add(scope);
        scope.SelectionChanged += (_, _) => { if (scope.SelectedIndex < 0) return; if (_npcStudio) _npcRole = scope.SelectedIndex; else _storyScope = scope.SelectedIndex; gamePage=0; listScroll.Offset=default; Filter(); if (!_npcStudio && _storyLayout>=3) DrawGraph(); };
        if (!_npcStudio && _project.Kind==Triforge.Modding.ProjectKind.Game)
        {
            var explore=GameAction("Explore all quests",()=>{
                if (connecting!=null) StopLink();
                finder.Text=""; mapRange.SelectedIndex=2; scope.SelectedIndex=4;
                split.SelectedIndex=4;
                DrawGraph();
            },"ExploreQuests");
            ToolTip.SetTip(explore,"Whole world · story scenes, characters, bosses and world changes");
            explore.HorizontalAlignment=HorizontalAlignment.Stretch;
            left.Children.Add(explore);
        }
        left.Children.Add(finder);
        left.Children.Add(resultCount);
        left.Children.Add(reset);
        finder.TextChanged += (_, _) => { if (_npcStudio) _npcSearch = finder.Text?.Trim() ?? ""; else _storySearch = finder.Text?.Trim() ?? ""; gamePage=0; listScroll.Offset=default; Filter(); if (!_npcStudio && _storyLayout>=3) DrawGraph(); };
        var roster = ActionButton(!_npcStudio ? "NPC Studio" : LegacyStoryEnabled ? "Story graph" : "Story", () =>
        {
            _npcStudio = !_npcStudio;
            ShowStory(_npcStudio && !npcs.Any(n => n.Id == _storyId) ? npcs.FirstOrDefault()?.Id ?? 0 : _storyId);
        });
        roster.Name = "NpcToggle";
        bar.Children.Add(roster);
        var puzzlesButton = ActionButton("Puzzles", () => ShowStory(_storyId, true));
        puzzlesButton.Name = "RoomPuzzles";
        bar.Children.Add(puzzlesButton);
        if (!_npcStudio) { bar.Children.Insert(0,split); bar.Children.Add(focus); bar.Children.Add(showAll); }
        focus.IsCheckedChanged += (_, _) => { _focusStory = focus.IsChecked; DrawGraph(); };
        add.Click+=(_,_)=>{
            if (_npcStudio) { Place(-2); return; }
            if (mapView.Creating) { StopLink(); return; }
            BeginPlacement(null);
        };
        if (!_npcStudio)
        {
            ToolTip.SetTip(add,"Click and choose a tile, or drag this button onto the map.");
            add.AddHandler(PointerMovedEvent,(_,e)=>{
                if (!e.GetCurrentPoint(add).Properties.IsLeftButtonPressed || !mapView.IsEffectivelyVisible) return;
                mapView.Preview(e.GetPosition(mapView),0);
            },Avalonia.Interactivity.RoutingStrategies.Tunnel,true);
            add.AddHandler(PointerReleasedEvent,(_,e)=>{
                if (e.InitialPressMouseButton!=Avalonia.Input.MouseButton.Left || !mapView.IsEffectivelyVisible) return;
                mapView.ClearPreview();
                if (mapView.TileAt(e.GetPosition(mapView)) is {} cell) mapView.Drop(0,cell);
            },Avalonia.Interactivity.RoutingStrategies.Tunnel,true);
        }
        add.IsEnabled=CanEditEvents;
        add.Classes.Add("gold");
        bar.Children.Add(add);
        if (!_npcStudio)
        {
            var scene = ActionButton("+ Scene", () => NewStoryScene(_storyMap));
            scene.Name="StoryNewScene"; scene.Classes.Add("gold");
            bar.Children.Add(scene);
        }
        var shared = _npcStudio ? ActionButton("+ Shopkeeper", () => Place(-3)) : ActionButton("+ Common", NewSharedStory);
        shared.IsEnabled = !_npcStudio || CanEditEvents;
        shared.Name = "StoryNewCommon";
        bar.Children.Add(shared);
        if (_npcStudio) bar.Children.Add(voices);
        bar.Children.Add(ActionButton("Undo", () => _ = History(true)));
        bar.Children.Add(ActionButton("Redo", () => _ = History(false)));
        bar.Children.Add(destinationPage);
        bar.Children.Add(unlock);
        bar.Children.Add(stop);
        destinationPage.SelectionChanged+=(_,_)=>Review();
        unlock.Click+=(_,_)=>{
            if (connecting is not int from || confirm.Tag is not int to) return;
            if (GateStory(from,page,to,destinationPage.SelectedIndex)>0) _=RefreshBook(to);
            else notice.Text="Could not add a condition. Check the target page and available switches.";
        };
        bar.Children.Add(confirm);
        stop.Click += (_, _) => StopLink();
        confirm.Click += (_, _) =>
        {
            if (connecting is int from && confirm.Tag is int to)
            {
                if (LinkStory(from, to, page)) ShowStory(from);
                else notice.Text = "Cannot add this call. Check for a duplicate, recursive call or missing page.";
            }
        };
        StopLink();
        var rail = new DockPanel { Width = 218, Margin = new Thickness(10), Children = { Docked(left, Dock.Top), listScroll } };
        var right=scrollInfo;
        graphCount.IsVisible = !_npcStudio;
        notice.FontSize=12;
        var center = new DockPanel { Background = Ui.MapBack, Children = { Docked(bar, Dock.Top), Docked(notice,Dock.Top) } };
        if (!_npcStudio)
        {
            graphCount.FontSize=12;
            center.Children.Add(Docked(graphCount,Dock.Top));
            center.Children.Add(Docked(mapHeading,Dock.Top));
            center.Children.Add(stage);
            MapHeader();
            _cancelStoryGesture=()=>{
                var view=(graph.Content as Grid)?.Children.FirstOrDefault() as StoryGraph;
                if (!mapView.Moving && view?.Moving!=true && !mapView.Creating && connecting==null) { ShowEditor(); return; }
                mapView.Cancel(); view?.CancelMove();
                StopLink();
            };
        }
        else center.Children.Add(graph);
        _storyView = StoryPanes(rail,center,right);
        _pages.Children.Add(_storyView);
        void DrawGraph()
        {
            if (_npcStudio) return;
            if (_storyLayout>=3)
            {
                var readable=events.Where(e=>InRange(e) && _storyScope<=4 && StoryMatches(e,_storySearch) &&
                    (_storyScope!=1 || FixedScene(e)) && (_storyScope!=2 || e.Id<0) && (_storyScope!=3 || e.Id>0)).ToList();
                var terms=_storySearch.Split(' ',StringSplitOptions.RemoveEmptyEntries);
                var context=game?.Entries.Where(e=>InGameRange(e) && (_storyScope==4 ? e.Quest : _storyScope is 0 or >=5) &&
                    (_storyScope<6 || (int)e.Group==_storyScope-6) && terms.All(t=>e.Search.Contains(t,StringComparison.OrdinalIgnoreCase))).ToList() ?? new();
                showAll.IsVisible=false; focus.IsEnabled=false;
                graphCount.Text=$"Story outline · {readable.Count} events · {context.Count:N0} game references";
                if (!mapView.Creating && connecting==null) notice.Text="Read the story below · Click an action to edit · + Scene starts a draft on any map";
                graph.Content=StoryOutline(readable,context,edges,Pick,SelectGame,ChangeMap,key=>NewStoryScene(key),
                    (key,id)=>StoryDatabaseTask=Database(key,id),currentEntry);
                return;
            }
            if (currentEntry!=null)
            {
                showAll.IsVisible=false;
                focus.IsEnabled=false;
                graphCount.Text="Game entry · Related scripts and places";
                if (!mapView.Creating) notice.Text="Select a related place or script below. Use the inspector to edit this entry.";
                graph.Content=GameConnections(currentEntry,events,game.Entries,Pick,SelectGame,Visit);
                return;
            }
            if (connecting==null && !mapView.Creating) notice.Text=help;
            bool near=focus.IsChecked==true && connecting==null && _storyId!=0;
            var local=events.Where(InRange).ToList();
            var ids=near ? new HashSet<int>{_storyId} : local.Select(n=>n.Id).ToHashSet();
            // Only expand one hop. Keep every event on the selected maps, even isolated ones.
            var links=edges.Where(e=>ids.Contains(e.From) || ids.Contains(e.To)).ToList();
            ids.UnionWith(links.SelectMany(e=>new[]{e.From,e.To}));
            var shown=events.Where(e=>ids.Contains(e.Id)).ToList();
            int external=shown.Count(e=>!InRange(e));
            showAll.IsVisible=near;
            focus.IsEnabled=connecting==null && _storyId!=0;
            graphCount.Text=$"{(near?"Direct links":_storyRange==2 || connecting!=null?"Whole world":_storyRange==1?"Selected maps":"This map")} · {shown.Count-external} {(shown.Count-external==1?"script":"scripts")}"+
                (external>0?$" + {external} linked elsewhere":"")+"    ·    Gold calls   Green state   Blue routes";
            graph.Content=shown.Count==0 ? Empty("Choose a game entry for its connections or click a tile to start a script.") :
                StoryCanvas(shown,links,_storyId,Pick,target=>{ if(connecting==null) StoryForm(Node(target)); },
                    map:mapView,connect:Wire);
        }
        DrawGraph();
        Filter();
        if (!_npcStudio) { Inspect(); _=Index(); }
    }
}
