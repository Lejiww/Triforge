using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Triforge.Editor.Views.Docking;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private bool _mapFocus,_focusRestoreInspector;
    /// <summary>The self test's hand on "slide away": the tiles and the maps at the edge; <paramref name="peek"/>: slid out.</summary>
    internal void TestAutoHideLibraries(bool enabled,bool peek=false)
    {
        foreach(var id in new[]{DockPanels.Maps,DockPanels.Tiles})_docks.Layout.GroupOf(id).Pinned=!enabled;
        SyncDocks();
        if(enabled&&peek)_docks.Front(DockPanels.Tiles,true);
    }

    private readonly ToggleButton _mapFocusButton=new(){Name="MapFocusMode",Content=Ui.WithText(Ui.Fit,"Hide panels",15),Padding=new Thickness(7,5)};
    private Control WorkspacePanelsBar()
    {
        _mapFocusButton.Click+=(_,_)=>SetMapFocus(_mapFocusButton.IsChecked==true);
        ToolTip.SetTip(_mapFocusButton,"Only the map and its tools, without the panels around it (Tab). Once more brings them back.");
        var items=new MenuFlyout{Placement=PlacementMode.BottomEdgeAlignedLeft};
        var menu=new Button{Name="WorkspacePanelPicker",Content=Ui.WithText(Ui.LayerLower,"Layout",15),Padding=new Thickness(7,5),Flyout=items};
        ToolTip.SetTip(menu,"Where the panels are: ready layouts, your own ones, and every panel to open, close or move. Panels also move by their title bars.");
        FillLayoutMenu(items.Items);
        items.Opening+=(_,_)=>FillLayoutMenu(items.Items);
        return new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,Children={_mapFocusButton,menu}};
    }
    private void SetMapFocus(bool focus)
    {
        bool changed=focus!=_mapFocus;
        if(focus&&changed){_focusRestoreInspector=_inspectDock.IsVisible;if(_inspectDock.IsVisible)HideInspector(false);}
        _mapFocus=focus;
        ArrangeWorkspace();
        if(!focus&&changed&&_focusRestoreInspector){_focusRestoreInspector=false;if(Shapes==null&&!GeneratorsOpen&&!ScratchHidesInspector)OpenInspector(_tab);}
        _map.Focus();
    }
    private void ApplyWorkspacePanelVisibility()
    {
        _mapFocusButton.IsChecked=_mapFocus;
        _shelf.IsVisible=_shelf.Child!=null&&!_mapFocus;
        SyncDocks();
    }
}
