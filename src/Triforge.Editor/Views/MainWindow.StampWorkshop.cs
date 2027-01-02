using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Views.Docking;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private DockPanel _stampPalettePanel,_stampBottomBody;
    private FrameBox _stampPaletteFrame;   // (the palette's frame in the left column, empty while the palette is in the bottom dock)
    private readonly DockPanel _stampScratchSide=new(){Name="StampScratchRightDock",Background=Ui.Island,IsVisible=false};
    private bool StampScratchDockVisible=>_stampScratchSide.IsVisible;
    private void ArrangeScratchRightDock(bool active)
    {
        if(_scratchWindow!=null&&(!active||_scratchPane?.IsVisible!=true||!ScratchMapReady))_scratchWindow.Close();
        bool shown=active&&!_mapFocus&&_scratchWindow==null&&_scratchPane?.IsVisible==true&&ScratchMapReady;
        bool opens=shown&&!_stampScratchSide.IsVisible;
        _stampScratchSide.IsVisible=shown;
        if(opens && _inspectDock.IsVisible && ScratchHidesInspector)HideInspector(true);
        if(opens)_docks.Front(DockPanels.Scratch);
    }
    private void CloseScratchRightDock()
    {
        if(_scratchToggle!=null)_scratchToggle.IsChecked=false;
        if(_scratchPane!=null)_scratchPane.IsVisible=false;
        ArrangeScratchRightDock(false);
    }
    private Control _stampMapTree,_stampCommands,_stampEventObject;
    private Border _stampDock;
    private WrapPanel _stampNav;
    private EditLayer _stampLastLayer=EditLayer.Lower;
    private readonly WrapPanel _stampToolRow=new(){Name="StampToolRibbon",ItemSpacing=6,LineSpacing=4,Margin=new Thickness(6,3),VerticalAlignment=VerticalAlignment.Center};
    private readonly ComboBox _stampJump=new(){Name="StampAssetCategory",MinWidth=150,MaxWidth=250,PlaceholderText="Jump to a group"};
    private bool _stampJumpUpdate,_stampArranging;
    // Layout is independent of the drawing workflow; the same palette/brush state is reused.
    private enum StampPlacement { Auto, Side, Bottom }
    private bool _stampBottom=true;
    private ComboBox _stampLayout;
    private ScrollViewer _stampInlineOptions,_stampPopupOptions;
    private Button _stampOptionsButton;
    private Flyout _stampOptionsFlyout;
    private void ArrangeStampOptions()
    {
        if(_stampOptionsButton==null)return;
        // A discoverable overflow menu, rather than a long clipped settings row.
        bool compact=_workspaceRoot.Bounds.Width>0&&_workspaceRoot.Bounds.Width<1220;
        if(compact&&_stampInlineOptions.Content==_stampToolRow)
        {
            _stampInlineOptions.Content=null;_stampPopupOptions.Content=_stampToolRow;
        }
        else if(!compact&&_stampPopupOptions.Content==_stampToolRow)
        {
            _stampOptionsFlyout.Hide();_stampPopupOptions.Content=null;_stampInlineOptions.Content=_stampToolRow;
        }
        _stampOptionsButton.IsVisible=compact;_stampInlineOptions.IsVisible=!compact;
    }
    private bool StampAssetPalette=>!EventsOn&&_stampBottom;
    // the tiles lie flat under the map (else in the form of a side panel)
    private bool TilesBelow=>DockPlan.SideOf(_docks.Layout,_docks.View with{Small=SmallWindow},DockPanels.Tiles)==DockSide.Bottom&&!_ownWindows.ContainsKey(DockPanels.Tiles);
    private void RefreshStampLayout()
    {
        bool next=TilesBelow;
        if(next==_stampBottom)return;
        if(!StampWorkshopActive){_stampBottom=next;return;}
        if(_stampArranging||_paletteDrag||_painting)return;
        _stampBottom=next;
        BuildPalette();
    }
    // the tiles' own switch in the bar: the same as moving their panel
    private StampPlacement StampPlaced=>_docks.Layout.SideOf(DockPanels.Tiles)!=DockSide.Bottom?StampPlacement.Side:_docks.Layout.GroupOf(DockPanels.Tiles).BesideWhenSmall?StampPlacement.Auto:StampPlacement.Bottom;
    private void ShowStampPlacement()
    {
        if(_stampLayout.SelectedIndex!=(int)StampPlaced)_stampLayout.SelectedIndex=(int)StampPlaced;
    }
    private void ChooseStampPlacement(StampPlacement placement)
    {
        if(placement==StampPlaced)return;
        var layout=_docks.Layout;
        if(placement==StampPlacement.Side)layout.Move(DockPanels.Tiles,layout.SideOf(DockPanels.Maps)==DockSide.Bottom?new DockSpot(DockSide.Left):new DockSpot(layout.SideOf(DockPanels.Maps),DockPanels.Maps,DockWhere.Before));
        else if(layout.SideOf(DockPanels.Tiles)==DockSide.Bottom)layout.GroupOf(DockPanels.Tiles).BesideWhenSmall=placement==StampPlacement.Auto;
        else layout.Move(DockPanels.Tiles,new DockSpot(DockSide.Bottom),placement==StampPlacement.Auto);
        layout.Open(DockPanels.Tiles);
        _mapFocus=false;
        KeepLayout();
        ApplyWorkspacePanelVisibility();ArrangeStampWorkshop();
    }
    private bool StampWorkshopActive=>_open!=null&&_openPicture!=null&&!EventsOn&&Shapes==null&&!GeneratorsOpen;

    // No copy of the tile palette: the original working controls are reparented
    // to the full-width dock, while the map tree remains independently visible.
    private void ArrangeStampWorkshop()
    {
        if(_docks==null||_stampArranging)return;
        _stampArranging=true;
        try
        {
            bool active=StampWorkshopActive;
            if(active){EnsureStampDock();ArrangeStampOptions();}
            bool bottom=active&&_stampBottom;
            if(bottom&&_stampPaletteFrame.Child==_stampPalettePanel)
            {
                _stampPaletteFrame.Child=null;_stampPaletteFrame.IsVisible=false;
                _stampPalettePanel.Children.Remove(_search);_search.Width=215;_search.Height=28;_search.MinHeight=0;_search.Padding=new Thickness(9,4);_search.Margin=new Thickness(0);_stampNav.Children.Insert(0,_search);
                _stampBottomBody.Children.Add(_stampPalettePanel);
            }
            else if(!bottom&&_stampBottomBody!=null&&_stampPalettePanel.Parent==_stampBottomBody)
            {
                _stampBottomBody.Children.Remove(_stampPalettePanel);
                _stampNav.Children.Remove(_search);_search.Width=_search.Height=double.NaN;_search.ClearValue(MinHeightProperty);_search.ClearValue(TextBox.PaddingProperty);_search.Margin=new Thickness(10,3,10,3);_stampPalettePanel.Children.Insert(2,Docked(_search,Dock.Top));
                _stampPaletteFrame.Child=_stampPalettePanel;_stampPaletteFrame.IsVisible=true;
            }
            if(active)
            {
                _stampEventObject.IsVisible=OpenPaints&&!UpperPainting;
                if(!_contextBar.Children.Contains(_stampCommands))_contextBar.Children.Add(_stampCommands);
                _contextBar.IsVisible=true;
                ArrangeScratchRightDock(true);
            }
            else
            {
                ArrangeScratchRightDock(false);
                if(_stampCommands!=null)_contextBar.Children.Remove(_stampCommands);
                _contextBar.IsVisible=_contextBar.Children.Count>0;
            }
        }
        finally{_stampArranging=false;ApplyEventListDockLayout();SyncDocks();}
    }
    private void EnsureStampDock()
    {
        if(_stampDock!=null)return;
        var scratch=CreateStampScratch();scratch.Width=double.NaN;
        _stampScratchSide.Children.Add(scratch);
        var toggle=StampScratchToggle();
        var nav=_stampNav=new WrapPanel{ItemSpacing=6,LineSpacing=3,Margin=new Thickness(8,2),VerticalAlignment=VerticalAlignment.Center,Children={_stampJump}};
        _stampJump.VerticalAlignment=VerticalAlignment.Center;_stampJump.MinHeight=28;_stampJump.Height=28;_stampJump.Padding=new Thickness(9,2);
        _stampEventObject=StampEventObjectButton();
        _stampLayout=new ComboBox{Name="StampLayout",ItemsSource=new[]{"Tiles: automatic","Tiles: at the side","Tiles: below"},SelectedIndex=(int)StampPlaced,MinWidth=120,FontSize=12,MinHeight=28};
        ToolTip.SetTip(_stampLayout,"Where the tile palette is. Automatic: below the map in a large window, at the side in a small one.");
        _stampLayout.SelectionChanged+=(_,_)=>{if(_stampLayout.SelectedIndex>=0)ChooseStampPlacement((StampPlacement)_stampLayout.SelectedIndex);};
        _stampJump.SelectionChanged+=(_,_)=>{
            if(_stampJumpUpdate||!StampWorkshopActive||_stampJump.SelectedItem is not string name)return;
            var card=_paletteHost.Children.FirstOrDefault(c=>c.Tag as string==name);
            if(card!=null){_paletteScroll.UpdateLayout();_paletteScroll.Offset=new Vector(card.Bounds.Left,0);}
        };
        _stampBottomBody=new DockPanel();
        _stampDock=new Border{Name="StampBottomDock",Background=Ui.Island,Child=_stampBottomBody};   // (its search and its list: in the panel's title bar, SyncDocks)
        // Keep the layout switch and Scratch discoverable; all existing settings remain in the scrollable ribbon.
        _stampInlineOptions=new ScrollViewer{Content=_stampToolRow,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
        _stampPopupOptions=new ScrollViewer{Width=340,MaxHeight=320,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        _stampOptionsFlyout=new Flyout{Content=_stampPopupOptions};
        _stampOptionsButton=new Button{Name="StampOptions",Content="Tile options",Flyout=_stampOptionsFlyout,MinHeight=28,Padding=new Thickness(8,3),IsVisible=false};
        ToolTip.SetTip(_stampOptionsButton,"More for drawing with tiles: stamps, auto edges, random tiles, neighboring maps");
        var fixedTools=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,Margin=new Thickness(5,2),Children={_stampLayout,toggle,_stampEventObject,_stampOptionsButton}};
        _stampCommands=new Border{Name="StampWorkshopOptions",Background=Ui.Island,BorderBrush=Ui.Line,BorderThickness=new Thickness(0,1,0,1),
            Child=new DockPanel{Children={Docked(fixedTools,Dock.Left),_stampInlineOptions}}};
        scratch.PropertyChanged+=(_,e)=>{if(e.Property==IsVisibleProperty)ArrangeStampWorkshop();};
    }
    private void StampOption(Control control)
    {
        if(EventsOn){_paletteHost.Children.Add(control);return;}
        // Move real brush tools into the context ribbon, leaving visual assets below.
        if(control is StackPanel panel)
        {
            foreach(var c in panel.Children.ToArray())
            {
                panel.Children.Remove(c);
                if(c is TextBlock)continue;
                CompactStampOption(c);_stampToolRow.Children.Add(c);
            }
        }
        else {CompactStampOption(control);_stampToolRow.Children.Add(control);}
    }
    private static void CompactStampOption(Control c)
    {
        c.VerticalAlignment=VerticalAlignment.Center;c.Margin=new Thickness(2,0);
        if(c is ComboBox box){box.MaxWidth=220;box.MinHeight=28;}
        if(c is Button b){b.MinHeight=28;b.Padding=new Thickness(6,3);b.FontSize=11.5;}
        if(c is CheckBox check){check.MinHeight=27;check.FontSize=11.5;}
    }
    private void FinishStampPalette(bool stamp)
    {
        _paletteScroll.HorizontalScrollBarVisibility=stamp?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;
        _paletteScroll.VerticalScrollBarVisibility=stamp?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;
        if(stamp)
        {
            // These original room catalogs have many items. Each stays independently
            // scrollable inside the bottom dock rather than clipping its later rows.
            foreach(var c in _paletteHost.Children.Where(c=>c.Name is "DoorsAndEntrances" or "DungeonKit").ToArray())
            {
                int at=_paletteHost.Children.IndexOf(c);_paletteHost.Children.Remove(c);
                _paletteHost.Children.Insert(at,new ScrollViewer{Width=300,Tag=c.Tag,Content=c,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            }
            foreach(var c in _paletteHost.Children.OfType<Control>())
            {
                c.VerticalAlignment=VerticalAlignment.Stretch;
                if(double.IsNaN(c.Width))c.MaxWidth=300;
            }
            var old=_stampJump.SelectedItem as string;
            var names=_paletteHost.Children.Select(c=>c.Tag as string).Where(s=>s!=null).Distinct().ToArray();
            _stampJumpUpdate=true;_stampJump.ItemsSource=names;if(old!=null&&names.Contains(old))_stampJump.SelectedItem=old;else _stampJump.SelectedIndex=-1;_stampJumpUpdate=false;
        }
        RefreshStampScratch();
        ArrangeStampWorkshop();
        ApplyWorkspacePanelVisibility();
        SyncGlobalStyle();
    }
}
