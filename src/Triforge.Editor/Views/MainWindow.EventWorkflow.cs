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
    private bool _eventCatalog;
    private bool _trapCatalog;
    private bool _eventCreationPending;
    private bool _eventTemplatesExpanded;
    private int _eventListFilter;
    private bool? _eventMapTreeOverride;
    private Button _eventMapsButton;
    private bool EventListSolo=>EventsOn&&(_eventMapTreeOverride??((_workspaceRoot?.Bounds.Height??650)<540));
    private void ApplyEventListDockLayout()
    {
        if(_eventMapsButton==null)return;
        _eventMapsButton.Content=EventListSolo?"Show maps":"Hide maps";
        _eventMapsButton.IsVisible=EventsOverMaps;
        SyncDocks();
    }
    private bool MatchesEventFilter(MapEvent ev)=>_eventListFilter switch
    {
        1=>ev.Source is ScriptRef,
        2=>ev.Kind==EventKind.Sprite||EventSprite(ev).Item1>=0,
        3=>ev.Kind==EventKind.Secret,
        4=>ev.Kind is EventKind.Entrance or EventKind.Hole or EventKind.Exit or EventKind.Door or EventKind.Travel or EventKind.Start or EventKind.GameStart or EventKind.Gate,
        5=>ev.Source is not ScriptRef,
        _=>true
    };
    private readonly List<(MapEvent Event, ToggleButton Button)> _eventRows = new();
    private Border _eventPlacementNotice;
    private TextBlock _eventPlacementText;
    internal bool EventPlacementActive => _placing is { Kind: PlaceKind.Script, Value: >= 0 } or { Kind: PlaceKind.InventoryChest or PlaceKind.RewardChest }
        || _placing?.Kind is PlaceKind.Sprite or PlaceKind.DungeonTrap or PlaceKind.Prefab;

    private static (string Title, string Detail, (string, bool) Icon) EventPreset(string kind) => kind switch
    {
        "person" => ("Person", "A character who talks when you interact.", Ui.Talk),
        "sign" => ("Message or sign", "Read a message at this spot.", Ui.Talk),
        "chest" => ("Treasure chest", "Give an item once; remember it was opened.", Ui.Chest),
        "door" => ("Door or travel", "Move the player to another place.", Ui.Door),
        "enemy" => ("Enemy encounter", "An enemy with editable attacks and behavior.", ("M3 3l4 1 12 12-3 3L4 7z M14 20l6-6 M17 17l4 4 M14 7l3-3 4-1-1 4-3 3 M4 14l6 6 M7 17l-4 4", true)),
        "touchreaction" => ("Touch reaction", "Touch an enemy for dialogue, a color flash, and an explosion.", Ui.Star),
        _ => ("Blank event", "Choose its trigger, appearance and commands.", Ui.Edit),
    };

    private Control EventPaletteHeader()
    {
        var choices = new StackPanel { Spacing = 5, Width = 300 };
        var flyout = new Flyout { Content = choices };
        void Preset(string kind, int value)
        {
            var (title, detail, icon) = EventPreset(kind);
            var words = new StackPanel { Spacing = 3, Children = {
                new TextBlock { Text = title, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = Ui.Muted }
            } };
            var row = new DockPanel { Children = { Docked(new Border { Child = Ui.Badge(icon, Ui.KindEvent, 32), Margin = new Thickness(0, 0, 10, 0) }, Dock.Left), words } };
            var option = new Button { Name = "EventPreset_" + kind, Content = row, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10, 8) };
            option.Click += (_, _) => { flyout.Hide(); BeginEventPlacement(value); };
            choices.Children.Add(option);
        }
        choices.Children.Add(new TextBlock { Text = "What are you making?", FontWeight = FontWeight.Bold, Margin = new Thickness(4, 2, 0, 5) });
        for (int i = 0; i < QuickEvents.Length; i++) Preset(QuickEvents[i].Kind, i + 1);
        Preset("blank", 0);
        var create = new Button { Name = "MapNewEvent", Content = "+ New event", Flyout = flyout, Classes = { "gold" },
            IsEnabled = CanEditEvents, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        ToolTip.SetTip(create, "Choose what it is, then click its place on the map. Esc stops.");
        // The primary view is an actual map-event list. Keep the classic asset
        // catalogs accessible without three competing toolbars occupying its space.
        var view=Combo(new[]{"Events on this map","Everything you can place","Traps"},_trapCatalog?2:_eventCatalog?1:0);
        view.Name="MapDockView";view.SelectionChanged+=(_,_)=>{int i=view.SelectedIndex;if(i>=0&&(_eventCatalog!=(i!=0)||_trapCatalog!=(i==2)))SelectEventCatalog(i!=0,i==2);};
        var filter=Combo(new[]{"All","Your own events","Enemies & people","Secrets","Doors & starts","The game's own objects"},_eventListFilter);
        filter.Name="MapEventFilter";filter.IsVisible=!_eventCatalog;filter.SelectionChanged+=(_,_)=>{if(filter.SelectedIndex>=0&&filter.SelectedIndex!=_eventListFilter){_eventListFilter=filter.SelectedIndex;BuildPalette();}};
        ToolTip.SetTip(filter,"Show only some of the events in the list");
        _eventPlacementText = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        var cancel = new Button { Content = "Cancel placement", Name = "CancelEventPlacement", FontSize = 12 };
        cancel.Click += (_, _) => CancelEventPlacement();
        _eventPlacementNotice = new Border { Background = Ui.Island, Padding = new Thickness(10), Child = new StackPanel {
            Spacing = 7, Children = { _eventPlacementText, cancel } } };
        UpdateEventPlacementHint();
        var header = new StackPanel { Spacing = 5, Margin = new Thickness(0, 2, 0, 4) };
        _eventDockPlacementSlot=new StackPanel{Name="DockPlaceables",IsVisible=false};
        if (!_compactPalette || string.IsNullOrWhiteSpace(_search.Text))
        {
            var templateShortcuts=new Expander{Name="EventTemplates",Header="Drag onto the map",IsExpanded=_eventTemplatesExpanded,Content=QuickEventBar(),HorizontalAlignment=HorizontalAlignment.Stretch};
            templateShortcuts.PropertyChanged+=(_,e)=>{if(e.Property==Expander.IsExpandedProperty)_eventTemplatesExpanded=templateShortcuts.IsExpanded;};
            _eventMapsButton=new Button{Name="EventListFocus",Content=EventListSolo?"Show maps":"Hide maps",Padding=new Thickness(6,4),FontSize=11.5};
            ToolTip.SetTip(_eventMapsButton,"Hides the map list below, so that this list has more room");
            _eventMapsButton.Click+=(_,_)=>{_eventMapTreeOverride=!EventListSolo;ApplyEventListDockLayout();};
            var actionRow=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto"),ColumnSpacing=4};actionRow.Children.Add(create);Grid.SetColumn(_eventMapsButton,1);actionRow.Children.Add(_eventMapsButton);
            header.Children.Add(actionRow);
            header.Children.Add(_eventDockPlacementSlot);
            header.Children.Add(templateShortcuts);
        }
        else header.Children.Add(_eventDockPlacementSlot);
        UpdateQuickPlacementBar();
        header.Children.Add(_eventPlacementNotice);
        header.Children.Add(view);
        header.Children.Add(filter);
        Avalonia.Threading.Dispatcher.UIThread.Post(ApplyEventListDockLayout);
        return header;
    }

    private Control QuickEventBar()
    {
        var tools = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), ColumnSpacing = 4 };
        foreach (var (kind, label) in new[] { ("person", "Person"), ("enemy", "Enemy"), ("chest", "Chest"), ("door", "Door") })
        {
            int preset = Array.FindIndex(QuickEvents, p => p.Kind == kind) + 1;
            var (title, detail, icon) = EventPreset(kind);
            var brush = kind == "chest" ? new PlaceBrush(PlaceKind.RewardChest, 0, title) : new PlaceBrush(PlaceKind.Script, preset, title);
            if (kind == "chest") detail = "Choose what is inside.";
            var tool = PlacementButton("QuickPlace_" + kind, label, Ui.Icon(icon, 16, Ui.Gold), brush,
                detail + " Drag to an empty tile or click, then place.", kind == "chest" ? BeginRewardPlacement : () => BeginEventPlacement(preset));
            tool.IsEnabled = CanEditEvents && !_bookBroken;
            Grid.SetColumn(tool, tools.Children.Count);
            tools.Children.Add(tool);
        }
        return tools;
    }

    private void SelectEventCatalog(bool catalog, bool traps)
    {
        if (traps != _trapCatalog && (_placing?.Kind is PlaceKind.Sprite or PlaceKind.DungeonTrap)) CancelEventPlacement();
        _eventCatalog = catalog;
        _trapCatalog = traps;
        _search.Text = "";
        _paletteScroll.Offset = default;
        BuildPalette();
    }

    internal void TestEventCatalog() => SelectEventCatalog(true, false);

    internal void BeginEventPlacement(int preset)
    {
        if (!CanEditEvents || _eventCreationPending || _openEventWindow != null || preset < 0 || preset > QuickEvents.Length) return;
        string kind = preset == 0 ? "blank" : QuickEvents[preset - 1].Kind;
        _placing = new PlaceBrush(PlaceKind.Script, preset, EventPreset(kind).Title);
        _doorBrush = false;
        _brushPiece = null; _templateBrush = null;
        SetTool(PaintTool.Pencil);
        UpdateGhost(); UpdateHint();
        _state.Text = $"Place {_placing.Name}: click an empty tile. Escape cancels.";
    }

    private void CancelEventPlacement()
    {
        _placing = null;
        SetTool(PaintTool.Select);
        UpdateGhost(); UpdateHint();
        _state.Text = "Placement cancelled. Select an event or choose New event.";
    }

    private void UpdateEventPlacementHint()
    {
        if (_eventPlacementNotice == null) return;
        _eventPlacementNotice.IsVisible = EventPlacementActive;
        if (EventPlacementActive) _eventPlacementText.Text = $"Placing {_placing.Name}\nClick an empty tile. {(_repeatPlacement ? "Repeat is on." : "Returns to Select.")} S / Esc cancels.";
    }

    private async Task PlaceEventPreset(PlaceBrush brush, PixelPoint cell)
    {
        if (_eventCreationPending || _openEventWindow != null) return;
        _eventCreationPending = true;
        try
        {
            object made = null;
            _placing = null;
            SetTool(PaintTool.Select);
            UpdateEventPlacementHint();
            await NewEvent(() => made = brush.Value > 0 && brush.Value <= QuickEvents.Length
                ? NewQuick(QuickEvents[brush.Value - 1].Kind, cell.X, cell.Y)
                : NewScript(cell.X, cell.Y));
            var created = _events.FirstOrDefault(e => made != null && Equals(e.Source, made));
            if (created != null)
            {
                _eventCatalog = _trapCatalog = false;
                _eventListFilter=0;
                _search.Text = "";
                FocusMapEvent(created, false);
            }
        }
        finally { _eventCreationPending = false; BuildPalette(); }
    }

    private void BuildMapEventBrowser(string query)
    {
        _eventRows.Clear();
        var found = _events.Where(e=>MatchesEventFilter(e)&&$"{e.Title} {e.Detail} {KindName(e.Kind)} {e.X},{e.Y} {e.X}, {e.Y}".Contains(query,StringComparison.OrdinalIgnoreCase)).ToList();
        _paletteHost.Children.Add(new TextBlock { Text=$"{_open.Label} · {found.Count}/{_events.Count} events", FontWeight=FontWeight.Bold,TextWrapping=TextWrapping.Wrap,
            Margin=new Thickness(4,7,4,5) });
        if (found.Count == 0)
        {
            _paletteHost.Children.Add(new TextBlock { Text = query.Length > 0 || _eventListFilter!=0 ? "No matching events on this map. Clear the search or change the filter."
                : "This map is ready for its first event. Choose New event, then click where it belongs.",
                TextWrapping = TextWrapping.Wrap, Foreground = Ui.Muted, Margin = new Thickness(4, 10) });
        }
        foreach (bool scripted in new[] { true, false })
        {
            var group = found.Where(e => (e.Source is ScriptRef) == scripted).ToList();
            if (group.Count == 0) continue;
            string label = scripted ? "Your events" : EmptyProject ? "Map objects" : "Base-game objects";
            _paletteHost.Children.Add(new TextBlock { Text = $"{label} · {group.Count}", FontSize = 12, Foreground = Ui.Muted, Margin = new Thickness(4, 10, 4, 5) });
            foreach (var ev in group)
            {
                string note = $"{KindName(ev.Kind)} · {ev.X}, {ev.Y}";
                if (ev.Source is ScriptRef reference && Script(reference.Id) is { } script && script.Pages.Count > 0)
                    note = (kTriggers.FirstOrDefault(t => t.Item1 == (int)script.Pages[0].Trigger).Item2 ?? "Event") + $" · {script.Pages.Count} " + (script.Pages.Count == 1 ? "page" : "pages") + $" · {ev.X}, {ev.Y}";
                var text = new StackPanel { Spacing = 3, Children = {
                    new TextBlock { Text = ev.Title, TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = note, TextWrapping = TextWrapping.Wrap, FontSize = 11.5, Opacity = .85 }
                } };
                var (sprite, variant) = EventSprite(ev);
                var icon = new Border { Width = 32, Height = 36, Child = sprite >= 0 ? SpritePictureControl(sprite, variant)
                    : Ui.Badge(kEventIcon[ev.Kind], kEventLook[ev.Kind].Color, 28), Margin = new Thickness(0, 2, 8, 0) };
                var button = new ToggleButton { Name = "MapEventRow", Tag = ev, IsChecked = ev == _chosenEvent,
                    Content = new DockPanel { Children = { Docked(icon, Dock.Left), text } },
                    HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Margin = new Thickness(0, 0, 0, 3), Padding = new Thickness(6) };
                button.Click += (_, _) => FocusMapEvent(ev);
                button.DoubleTapped += (_, e) => { if (HasEventWindow(ev)) CampaignAction = EditEvent(ev); e.Handled = true; };
                ToolTip.SetTip(button, HasEventWindow(ev) ? "Click to find and inspect. Double-click to edit." : "Click to find and inspect this map object.");
                _eventRows.Add((ev, button)); _paletteHost.Children.Add(button);
            }
        }
        if (_paletteDim != null) _paletteDim.Opacity = 1;
        ShowLayerButtons();
    }

    internal void FocusMapEvent(MapEvent ev, bool center = true)
    {
        if (!_events.Contains(ev)) return;
        _placing = null;
        SetTool(PaintTool.Select);
        ChooseOnly(ev);
        OpenInspector(SideTab.Edit);
        if (center)
        {
            double size = _map.Scale * 16;
            _mapScroll.Offset = new Vector(Math.Max(0, (ev.X + .5) * size + 18 - _mapScroll.Viewport.Width / 2),
                Math.Max(0, (ev.Y + .5) * size + 18 - _mapScroll.Viewport.Height / 2));
        }
        UpdateEventBrowserSelection();
    }

    private void UpdateEventBrowserSelection()
    {
        foreach (var (ev, button) in _eventRows) button.IsChecked = ev == _chosenEvent;
    }

    private string EventPageCaption(EventPage page, int index)
    {
        string state = page.Switch1 > 0 ? _book.SwitchName(page.Switch1) : page.Switch2 > 0 ? _book.SwitchName(page.Switch2)
            : !string.IsNullOrWhiteSpace(page.SelfSwitch) ? $"Local switch {page.SelfSwitch}" : page.Variable > 0 ? _book.VariableName(page.Variable)
            : page.Item >= 0 ? "Has item" : "Default";
        if (string.IsNullOrWhiteSpace(state)) state = "Conditional";
        if (state.Length > 28) state = state[..25] + "…";
        return $"{index + 1} · {state}";
    }

    private readonly Dictionary<string, bool> _eventDisclosures = new();
    private ScrollViewer _eventSettingsScroll;

    private Control EventDisclosure(string name, Control header, Control content, bool expanded)
    {
        var control = new Expander { Name = name, Header = header, Content = content, HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, IsExpanded = _eventDisclosures.GetValueOrDefault(name, expanded) };
        control.PropertyChanged += (_, change) => { if (change.Property == Expander.IsExpandedProperty) _eventDisclosures[name] = control.IsExpanded; };
        return control;
    }

    private Control EventAppearanceHeading(EventPage page)
    {
        var picture = new Border { Width = 48, Height = 48, Margin = new Thickness(0, 0, 10, 0),
            Child = page.Sprite >= 0 ? SpritePictureControl(page.Sprite, page.EnemyVariant) : Ui.Badge(Ui.Talk, Ui.KindEvent, 36) };
        var caption = new TextBlock { Name = "EventAppearanceCaption", Text = "Loading appearance…", TextWrapping = TextWrapping.Wrap, FontSize = 12, Opacity = .85 };
        _ = DescribeSpritePreview(caption, page);
        return new DockPanel { Children = { Docked(picture, Dock.Left), new StackPanel { Spacing = 3, Children = {
            new TextBlock { Text = "Appearance & movement", FontWeight = FontWeight.SemiBold },
            caption
        } } } };
    }
}
