using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private bool _repeatPlacement;
    private bool _placingFromTool;
    private readonly Dictionary<string,Button> _quickSpawnButtons = new();
    private readonly Dictionary<string,Border> _quickSpawnArt = new();
    private readonly Dictionary<string,int> _quickSpawnShown = new();
    private ToggleButton _repeatPlaceButton;
    private Border _quickPlacementHost;
    private TextBlock _quickPlacementTitle;
    private readonly StackPanel _eventRibbonSlot=new(){Name="EventPlacementRibbon",Orientation=Orientation.Horizontal,IsVisible=false};
    private StackPanel _eventDockPlacementSlot;
    private bool PlacementRibbonFits => (_workspaceRoot?.Bounds.Width??0)>=(InRoomObjects?1650:1500);
    internal Window PlacementPaletteWindow;
    internal Task QuickPlacementAction = Task.CompletedTask;
    private sealed record PlacementChoice(PlaceBrush Brush, Func<Control> Art);

    private static readonly (string Category, ActorKind[] Kinds)[] SpawnFamilies =
    [
        ("Enemies", [ActorKind.Enemy]), ("People", [ActorKind.Npc]),
        ("Bosses", [ActorKind.Boss]), ("Traps", [ActorKind.Hazard]),
        ("Things", [ActorKind.Pickup, ActorKind.Prop, ActorKind.Projectile, ActorKind.Effect, ActorKind.Weapon])
    ];
    private IEnumerable<string> PlacementCategoriesForMap()
    {
        yield return "All sprites";
        foreach (var f in SpawnFamilies) yield return f.Category;
        yield return "Events & rewards";
        yield return "Ambient effects";
        if (InRoomObjects) yield return "Room objects";
        yield return "Secrets";
    }

    private Control QuickPlacementBar()
    {
        // Reuse the same controls when the dock rebuilds after a search, map
        // change, or switching between its pinned and scrolling header.
        if(_quickPlacementHost!=null)return _quickPlacementHost;
        var row = new WrapPanel { ItemSpacing=3, LineSpacing=3, VerticalAlignment=VerticalAlignment.Center };
        foreach (var (category, label, fallback) in new[] {
            ("Enemies","Enemies",Ui.Star), ("People","People",Ui.Talk),
            ("Traps","Traps",Ui.Star), ("Secrets","Secrets",Ui.Star), ("Events & rewards","Place",Ui.Chest),
            ("Room objects","Props",Ui.Pot), ("All sprites","Browse",Ui.Picture) })
        {
            string name = category;
            var icon = new Border { Width=22, Height=22, Child=Ui.Icon(fallback,18,Ui.Gold) };
            var button = new Button { Name="QuickSpawn"+label, Padding=new Thickness(5,4),
                Content=new StackPanel { Orientation=Orientation.Horizontal, Spacing=4, Children={icon,
                    new TextBlock { Text=label=="Place"?"Events & items":label=="Browse"?"Everything":label=="Props"?"Objects":label, FontSize=11.5, VerticalAlignment=VerticalAlignment.Center } }} };
            ToolTip.SetTip(button, category=="Events & rewards" ? "Chests, doors, signs, switches and empty events. Choose one, then click the map." : $"Pictures of {(category=="All sprites"?"everything that can be placed":category.ToLowerInvariant())}. Choose one, then click the map.");
            AutomationProperties.SetName(button, "Browse "+category);
            button.Click += (_,_) => OpenPlacementPalette(name);
            _quickSpawnButtons[category]=button; _quickSpawnArt[category]=icon; row.Children.Add(button);
        }
        _repeatPlaceButton = new ToggleButton { Name="RepeatPlacement", Content="Keep placing", Padding=new Thickness(5,4), FontSize=11.5 };
        _repeatPlaceButton.Click += (_,_) => { _repeatPlacement = _repeatPlaceButton.IsChecked == true; UpdateHint(); };
        ToolTip.SetTip(_repeatPlaceButton,"Off: one is placed, then you are back at Select. On: every click places one more, until you press S or Esc.");
        row.Children.Add(_repeatPlaceButton);
        _quickPlacementTitle=new TextBlock{Text="Put on the map",FontWeight=FontWeight.SemiBold,FontSize=12,Foreground=Ui.Muted};
        _quickPlacementHost=new Border { Name="EventPlacementLibrary", Background=Ui.Island2, CornerRadius=new CornerRadius(5), Padding=new Thickness(5), ClipToBounds=true,
            Child=new StackPanel{Spacing=4,Children={_quickPlacementTitle,row}} };
        return _quickPlacementHost;
    }
    private void UpdateQuickPlacementBar()
    {
        EventMode.IsEnabled=_open!=null && CanEditEvents && !_bookBroken;
        if (_repeatPlaceButton == null)
        {
            if(!EventsOn)return;
            QuickPlacementBar();
        }
        bool available = _open != null && CanEditEvents && !_bookBroken && Shapes == null && !GeneratorsOpen;
        foreach (var (category, button) in _quickSpawnButtons)
        {
            button.IsEnabled = available;
            button.IsVisible = (category!="Room objects" || InRoomObjects) &&
                (category!="Secrets" || InRoomObjects || _open?.Kind==MapKind.Field || _open is {Kind:MapKind.Area,Id:<0x80});
            var family=SpawnFamilies.FirstOrDefault(f=>f.Category==category).Kinds;
            if(family==null || s_spriteKinds.Count==0 || _quickSpawnShown.ContainsKey(category)) continue;
            var candidate=SpriteChoices.FirstOrDefault(s=>s_spriteKinds.TryGetValue(s.Type,out var k)&&family.Contains(k));
            if(candidate==default)continue;
            _quickSpawnShown[category]=candidate.Type;
            _quickSpawnArt[category].Child=new Viewbox { Width=22,Height=22,Child=SpritePictureControl(candidate.Type) };
        }
        bool active=Shapes==null && !GeneratorsOpen && EventsOn;
        bool inline=active&&PlacementRibbonFits;
        var host=inline?_eventRibbonSlot:_eventDockPlacementSlot;
        if(active && host!=null && _quickPlacementHost.Parent!=host)
        {
            if(_quickPlacementHost.Parent is Panel old)old.Children.Remove(_quickPlacementHost);
            host.Children.Add(_quickPlacementHost);
        }
        _quickPlacementTitle.IsVisible=!inline;
        _quickPlacementHost.Padding=inline?new Thickness(3,0):new Thickness(5);
        _quickPlacementHost.IsVisible=active;
        _eventRibbonSlot.IsVisible=inline;
        if(_eventDockPlacementSlot!=null)_eventDockPlacementSlot.IsVisible=active&&!inline;
        _repeatPlaceButton.IsEnabled=available;
        _repeatPlaceButton.IsChecked=_repeatPlacement;
    }

    private IEnumerable<PlacementChoice> SpawnChoices(string category)
    {
        if(category=="Ambient effects")
        {
            // Optional, event-backed decorations, not native construction assets.
            foreach(var effect in PrefabChoices())yield return effect;
            yield break;
        }
        var kinds=SpawnFamilies.FirstOrDefault(f=>f.Category==category).Kinds;
        if (category=="All sprites" || kinds!=null)
        {
            foreach (var s in SpriteChoices.Where(s=>s_spriteKinds.TryGetValue(s.Type,out var k)&&(kinds==null||kinds.Contains(k))))
                yield return new(new(PlaceKind.Sprite,s.Type,s.Name),()=>SpritePictureControl(s.Type));
            foreach (var v in _sprites?.Variants ?? new())
                if(kinds==null||kinds.Contains(v.Kind))
                    yield return new(new(PlaceKind.Sprite,VariantBrush+v.Variant,v.Name),()=>SpritePictureControl(v.Id,v.Variant));
            if(category=="Traps" && InRoomObjects)
            {
                yield return new(new(PlaceKind.DungeonTrap,(int)TrapKind.RollingBalls,"Rolling balls"),()=>Ui.Badge(Ui.Star,Ui.KindThing,38));
                yield return new(new(PlaceKind.DungeonTrap,(int)TrapKind.RoomCannons,"Room cannons"),()=>Ui.Badge(Ui.Star,Ui.KindThing,38));
            }
            yield break;
        }
        if(category=="Events & rewards")
        {
            yield return new(new(PlaceKind.Script,0,"Blank event"),()=>Ui.Badge(Ui.Edit,Ui.KindEvent,38));
            for(int i=0;i<QuickEvents.Length;i++)
            {
                var preset=EventPreset(QuickEvents[i].Kind);
                yield return new(new(PlaceKind.Script,i+1,preset.Title),()=>Ui.Badge(preset.Icon,Ui.KindEvent,38));
            }
            yield return new(new(PlaceKind.RewardChest,0,"Choose treasure / item"),()=>Ui.Badge(Ui.Chest,Ui.KindThing,38));
            if(_open?.Kind==MapKind.Area)
            {
                yield return new(new(PlaceKind.Entrance,0,"Entrance"),()=>Ui.Badge(Ui.Door,Ui.KindEntrance,38));
                yield return new(new(PlaceKind.Hole,0,"Hole"),()=>Ui.Badge(Ui.Hole,Ui.KindHole,38));
                yield return new(new(PlaceKind.WayOut,0,"Exit"),()=>Ui.Badge(Ui.WayOut,Ui.KindExit,38));
            }
            yield break;
        }
        if(category=="Room objects" && InRoomObjects)
        {
            yield return new(new(PlaceKind.Block,0,"Pushable block"),()=>Ui.Badge(Ui.Block,Ui.KindThing,38));
            yield return new(new(PlaceKind.Torch,0,"Torch"),()=>Ui.Badge(Ui.Torch,Ui.KindThing,38));
            yield return new(new(PlaceKind.Pot,0,"Pot"),()=>Ui.Badge(Ui.Pot,Ui.KindThing,38));
            yield return new(new(PlaceKind.Chest,0,"Chest"),()=>Ui.Badge(Ui.Chest,Ui.KindThing,38));
            foreach(var (type,label) in WallTools)
                yield return new(new(PlaceKind.WallDoor,(int)type,label),()=>Ui.Badge(Ui.Door,Ui.KindEntrance,38));
            foreach(var p in _pieces.Where(p=>p.Here).OrderBy(p=>p.Name))
                yield return new(new PlaceBrush(PlaceKind.RoomPiece,p.Id,p.Name){Piece=p},()=>Fitted(Bitmaps.From(Pic(p.Rgba,p.W*8,p.H*8)),p.W*8,p.H*8));
            yield break;
        }
        if(category=="Secrets")
        {
            if(!InRoomObjects&&_open?.Kind!=MapKind.Field&&_open is not {Kind:MapKind.Area,Id:<0x80})yield break;
            var codes=InRoomObjects ? RoomEvents.PotCodes.Where(c=>c!=0) : SecretCodesHere;
            Func<int,string> nameOf=InRoomObjects?RoomEvents.PotName:Events.SecretName;
            foreach(var code in Once(codes,nameOf))
            {
                string name=nameOf(code);
                yield return new(new(PlaceKind.Secret,code,name),()=>SecretPicture(code));
            }
        }
    }
    private string QuickPlacementProblem(PlaceBrush b)
    {
        if (b.Kind==PlaceKind.Sprite)return SpritePlacementProblem(b);
        if (b.Kind==PlaceKind.DungeonTrap && RoomTrapCount()>=8)return "All eight trap slots are used.";
        if (b.Kind==PlaceKind.Block && !RoomPropAvailable(_ro.Get(_open.Id),false))return "No free pushable block slots.";
        if (b.Kind==PlaceKind.Torch && !RoomPropAvailable(_ro.Get(_open.Id),true))return "No free torch slots.";
        return null;
    }

    private void OpenPlacementPalette(string category, PixelPoint? target=null)
    {
        if(_open==null||!CanEditEvents||_bookBroken||Shapes!=null||GeneratorsOpen||_placingFromTool)return;
        PlacementPaletteWindow?.Close();
        var map=_open;
        var search=new TextBox { Name="SpawnSearch", PlaceholderText="Search by name..." };
        var tab=new ComboBox { Name="SpawnCategory",ItemsSource=PlacementCategoriesForMap().ToArray(),SelectedItem=category,MinWidth=160 };
        var grid=new WrapPanel { ItemSpacing=6,LineSpacing=6,Margin=new Thickness(4) };
        var hint=new TextBlock { Name="SpawnHint",TextWrapping=TextWrapping.Wrap,Foreground=Ui.Muted };
        var counter=new TextBlock { TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center };
        var previous=new Button { Name="SpawnPrevious",Content="Previous" };
        var next=new Button { Name="SpawnNext",Content="Next" };
        int page=0;
        var window=PlacementPaletteWindow=new Window { Name="MapPlacementPalette", Title=target is {} c?$"Place at {c.X}, {c.Y}":"Map placement palette",
            Width=820,Height=650,MinWidth=440,MinHeight=360,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false };
        var top=new StackPanel { Spacing=8,Margin=new Thickness(12),Children={new TextBlock{Text=target==null?"Choose what to place":"Choose what goes on this tile",FontSize=19,FontWeight=FontWeight.SemiBold},
            new DockPanel{Children={Docked(tab,Dock.Left),search}},hint}};
        var bottom=new DockPanel { Margin=new Thickness(12),Children={Docked(next,Dock.Right),Docked(previous,Dock.Right),counter} };
        window.Content=new DockPanel { Background=Ui.Bg,Children={Docked(top,Dock.Top),Docked(bottom,Dock.Bottom),new ScrollViewer{Content=grid,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}}};
        void Fill()
        {
            if(_open!=map){window.Close();return;}
            var choices=SpawnChoices(tab.SelectedItem as string??category).Where(c=>Matches(c.Brush.Name,search.Text?.Trim()??"")).ToArray();
            const int size=48;
            page=Math.Clamp(page,0,Math.Max(0,(choices.Length-1)/size)); grid.Children.Clear();
            hint.Text=(tab.SelectedItem as string)=="Secrets" ? (InRoomObjects?"Choose what a pot hides, then place it on a pot tile.":"Choose what a bush or rock hides, then place it on a matching tile. Draw the bush or rock first, with Tiles or Terrain.") : target==null?"Choose one, then click the map. S or Esc goes back to Select.":"The chosen object will be placed at the clicked tile, if it is valid and clear.";
            foreach(var choice in choices.Skip(page*size).Take(size))
            {
                var brush=choice.Brush; string reason=QuickPlacementProblem(brush);
                var button=new Button { Name="SpawnChoice_"+brush.Kind+"_"+brush.Value, Tag=brush,Width=104,Height=92,Padding=new Thickness(4),IsEnabled=reason==null,
                    VerticalContentAlignment=VerticalAlignment.Top,HorizontalContentAlignment=HorizontalAlignment.Center,
                    Content=new StackPanel{Spacing=3,Children={new Border{Height=46,Child=choice.Art()},new TextBlock{Text=brush.Name,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,FontSize=11.5}}}};
                AutomationProperties.SetName(button,brush.Name); ToolTip.SetTip(button,reason??(brush.Kind==PlaceKind.Prefab?MapPrefabs.All[brush.Value].Description:brush.Name)+" - "+(target==null?"choose placement brush":"place at this tile"));
                button.Click+=(_,_)=>{if(_open!=map)return;window.Close();QuickPlacementAction=ChooseQuickPlacement(brush,target,map);};
                grid.Children.Add(button);
            }
            if(choices.Length==0)grid.Children.Add(Muted("No matching objects in this category."));
            counter.Text=choices.Length==0?"0 results":$"{page*size+1}-{Math.Min((page+1)*size,choices.Length)} of {choices.Length}";
            previous.IsEnabled=page>0;next.IsEnabled=(page+1)*size<choices.Length;
        }
        search.TextChanged+=(_,_)=>{page=0;Fill();}; tab.SelectionChanged+=(_,_)=>{page=0;Fill();};
        previous.Click+=(_,_)=>{page--;Fill();};next.Click+=(_,_)=>{page++;Fill();};
        window.Closed+=(_,_)=>{if(PlacementPaletteWindow==window) PlacementPaletteWindow=null;};
        window.KeyDown+=(_,e)=>{if(e.Key==Key.Escape){window.Close();e.Handled=true;}};
        Fill();TitleChrome.Dialog(window);FitGenerator(window);window.Show(this);search.Focus();
    }
    private async Task ChooseQuickPlacement(PlaceBrush brush,PixelPoint? target, MapNode map)
    {
        if(_open!=map||Shapes!=null||GeneratorsOpen)return;
        string problem=QuickPlacementProblem(brush); if(problem!=null){_state.Text=problem;return;}
        bool roomObject=brush.Kind is PlaceKind.RoomPiece or PlaceKind.WallDoor or PlaceKind.Block or PlaceKind.Torch or PlaceKind.Pot or PlaceKind.Chest;
        if(roomObject){if(EventsOn)SetLayer(EditLayer.Lower);}
        else if(!EventsOn)SetLayer(EditLayer.Events);
        if(_open!=map)return;
        if(target is {} c)
        {
            var drag=new PlacementDrag("quick",map,brush);
            if(!CanDropPlacement(drag,c)){_state.Text="Cannot place "+brush.Name+" here. Choose a clear tile on an editable layer.";return;}
            if(brush.Kind==PlaceKind.WallDoor)PutDoor(c,brush.Value);
            else if(brush.Kind==PlaceKind.RoomPiece)PutPiece(c,brush.Piece);
            else await PutFromTool(brush,c,oneShot:true);
            SetTool(PaintTool.Select);return;
        }
        if(brush.Kind==PlaceKind.RoomPiece)
        {
            _placing=null;_brushPiece=brush.Piece;_templateBrush=null;SetTool(PaintTool.Pencil);
        }
        else if(brush.Kind==PlaceKind.WallDoor)ChooseDoorBrush(brush.Value);
        else BeginKitPlacement(brush);
        _map.Focus();
    }
    private async Task PutFromTool(PlaceBrush brush,PixelPoint c,bool oneShot=false)
    {
        if(_placingFromTool)return;
        var map=_open;
        var before=Position;
        _placingFromTool=true;
        try
        {
            await Put(brush,c);
            if(_open==map&&(Position!=before||brush.Kind is PlaceKind.Block or PlaceKind.Torch)&&(oneShot||!_repeatPlacement)&&_placing==brush)
                SetTool(PaintTool.Select);
        }
        finally {_placingFromTool=false;}
    }
}
