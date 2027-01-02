using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Native tile references retain the source look, even after changing maps. Scratch is not a map
    // and has no project journal entry; only Use/Keep creates a brush or an explicitly named object.
    private Control _scratchPane;
    private Window _scratchWindow;
    private Button _scratchPopButton;
    private ToggleButton _scratchToggle;
    private PixelGrid _scratchGrid;
    private TextBlock _scratchStatus;
    private TextBox _scratchName;
    private Button _scratchUndoButton,_scratchRedoButton;
    private ToggleButton _scratchSelect;
    private int[,] _scratchCells=ScratchBlank(16,10);
    private readonly Dictionary<int,uint[]> _scratchArt=new();
    private readonly Stack<int[,]> _scratchUndo=new(),_scratchRedo=new();
    private PixelPoint _scratchLast,_scratchAnchor;
    private PixelRect? _scratchSelection;
    private bool _scratchErase,_scratchDrawing,_scratchSelecting,_scratchBusy;
    internal Task ScratchAction=Task.CompletedTask;
    internal int[,] ScratchSnapshot => (int[,])_scratchCells.Clone();
    internal PixelGrid ScratchBoard => _scratchGrid;
    internal string ScratchStatus => _scratchStatus?.Text;
    private bool ScratchMapReady=>_open!=null && _openPicture!=null && OpenPaints && !InRoomObjects && !EventsOn && Shapes==null && !GeneratorsOpen;
    private static int[,] ScratchBlank(int w,int h)
    {
        var a=new int[h,w];for(int y=0;y<h;y++)for(int x=0;x<w;x++)a[y,x]=-1;return a;
    }
    private int ScratchRef(int tile,int look)=>tile<0?-1:tile>=BookMap.KeptBase?tile:BookMap.Keep(look,tile);
    private bool ScratchNative(int tile)=>tile==-1 || tile>=0 && !IsOwnClipboardTile(tile) && BookMap.GameTile(tile)<_tiles.GameCount && IsClipboardTile(tile);

    internal Control CreateStampScratch()
    {
        if(_scratchPane!=null)return _scratchPane;
        _scratchGrid=new PixelGrid{Name="StampScratchBoard",CellSize=16,Scale=1.5,ShowGrid=true,Focusable=true,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
        _scratchStatus=new TextBlock{Foreground=Ui.Muted,FontSize=11,TextWrapping=TextWrapping.Wrap};
        _scratchName=new TextBox{Name="StampScratchName",PlaceholderText="Object name",MaxLength=64,Width=135};
        Button Button(string name,string text,string tip,Action action)
        {
            var b=new Button{Name=name,Content=text,Padding=new Thickness(7,3),MinHeight=26,FontSize=11.5};
            ToolTip.SetTip(b,tip);b.Click+=(_,_)=>action();return b;
        }
        _scratchSelect=new ToggleButton{Name="StampScratchSelect",Content=Ui.WithText(Ui.Marquee,"Select",14),Padding=new Thickness(5,3),MinHeight=26};
        ToolTip.SetTip(_scratchSelect,"On: drag to select tiles. Off: draw with the chosen tiles. Right-drag erases.");
        _scratchSelect.Click+=(_,_)=>{if(_scratchSelect.IsChecked!=true){_scratchSelection=null;_scratchGrid.Chosen=null;}_scratchGrid.Focus();};
        _scratchUndoButton=Button("ScratchUndo","Undo","Take back the last change on the scratchpad",()=>ScratchHistory(_scratchUndo,_scratchRedo));
        _scratchRedoButton=Button("ScratchRedo","Redo","Put the last change on the scratchpad back",()=>ScratchHistory(_scratchRedo,_scratchUndo));
        var tools=new WrapPanel{ItemSpacing=4,LineSpacing=3,Children={_scratchSelect,
            Button("ScratchSample","From map","Copy the area selected on the map, or the chosen tiles, to the scratchpad",ScratchImportCurrent),
            Button("ScratchCopy","Copy","Copy the selected tiles, empty places too",()=>ScratchAction=ScratchCopy()),
            Button("ScratchPaste","Paste","Paste copied tiles here. The map does not change.",()=>ScratchAction=ScratchPaste()),
            _scratchUndoButton,_scratchRedoButton,
            Button("ScratchClear","Clear","Empty the scratchpad (Undo brings it back)",()=>{ScratchRemember();_scratchCells=ScratchBlank(_scratchCells.GetLength(1),_scratchCells.GetLength(0));ScratchRender();}),
            Button("ScratchGrow","Bigger","Make the scratchpad bigger (up to 64 × 64)",()=>{int w=Math.Min(64,_scratchCells.GetLength(1)+8),h=Math.Min(64,_scratchCells.GetLength(0)+4);if(w!=_scratchCells.GetLength(1)||h!=_scratchCells.GetLength(0)){ScratchRemember();_scratchCells=BrushWindow.Crop(_scratchCells,new(0,0,w,h));ScratchRender();}}),
            Button("ScratchUse","Draw with it","Draw on the map with what is selected here, or with all of it",()=>ScratchAction=ScratchUse(false)),
            _scratchName,Button("ScratchKeep","Keep","Put it into My objects and draw with it",()=>ScratchAction=ScratchUse(true))}};
        _scratchPopButton=Button("ScratchDock","Back to its place","Close this window. The scratchpad goes back to its place.",ToggleScratchWindow);
        _scratchPopButton.IsVisible=false;_scratchPopButton.HorizontalAlignment=HorizontalAlignment.Right;   // (in its own window only)
        var header=new StackPanel{Spacing=3,Children={_scratchPopButton,tools,_scratchStatus}};
        var holder=new ScrollViewer{Content=_scratchGrid,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Ui.MapBack};
        _scratchPane=new Border{Name="StampScratchPane",IsVisible=false,Padding=new Thickness(8,4),Background=Ui.Island,Child=new DockPanel{Children={Docked(header,Dock.Top),holder}}};
        _scratchGrid.CellPressed+=(p,r)=>
        {
            if(!ScratchMapReady||_scratchBusy)return;_scratchGrid.Focus();_scratchAnchor=_scratchLast=p;
            _scratchSelecting=_scratchSelect.IsChecked==true&&!r;_scratchDrawing=!_scratchSelecting;_scratchErase=r;
            if(_scratchSelecting){_scratchSelection=Span(p,p);_scratchGrid.Chosen=_scratchSelection;return;}
            ScratchRemember();_scratchSelection=null;_scratchGrid.Chosen=null;ScratchDraw(p);ScratchRender();
        };
        _scratchGrid.CellDragged+=p=>{if(_scratchSelecting){_scratchSelection=Span(_scratchAnchor,p);_scratchGrid.Chosen=_scratchSelection;}else if(_scratchDrawing){foreach(var q in LineCells(_scratchLast,p).Skip(1))ScratchDraw(q);_scratchLast=p;ScratchRender();}};
        _scratchGrid.CellReleased+=p=>{_scratchDrawing=_scratchSelecting=false;};
        _scratchGrid.KeyDown+=(_,e)=>
        {
            if(e.KeyModifiers!=KeyModifiers.Control)return;
            switch(e.Key){case Key.C:ScratchAction=ScratchCopy();break;case Key.V:ScratchAction=ScratchPaste();break;case Key.Z:ScratchHistory(_scratchUndo,_scratchRedo);break;case Key.Y:ScratchHistory(_scratchRedo,_scratchUndo);break;case Key.A:_scratchSelection=new PixelRect(0,0,_scratchCells.GetLength(1),_scratchCells.GetLength(0));_scratchGrid.Chosen=_scratchSelection;break;default:return;}
            e.Handled=true;
        };
        Closed+=(_,_)=>{_scratchGrid.Bitmap?.Dispose();_scratchArt.Clear();};
        RefreshStampScratch();return _scratchPane;
    }
    private void ToggleScratchWindow()
    {
        if(_scratchWindow!=null){_scratchWindow.Close();return;}
        if(!ScratchMapReady||_scratchPane==null||!_scratchPane.IsVisible)return;
        _stampScratchSide.Children.Remove(_scratchPane);
        var window=_scratchWindow=new Window{Title="Scratchpad",Width=460,Height=560,MinWidth=285,MinHeight=300,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,Background=Ui.Island};
        window.Content=_scratchPane;_scratchPopButton.IsVisible=true;
        window.Closed+=(_,_)=>{
            window.Content=null;_scratchWindow=null;_scratchPopButton.IsVisible=false;
            if(!_stampScratchSide.Children.Contains(_scratchPane))_stampScratchSide.Children.Add(_scratchPane);
            ArrangeStampWorkshop();
        };
        ArrangeStampWorkshop();window.Show(this);
    }
    internal Window ScratchFloatingWindow=>_scratchWindow;
    internal ToggleButton StampScratchToggle()
    {
        if(_scratchToggle!=null)return _scratchToggle;
        _scratchToggle=new ToggleButton{Name="ShowStampScratch",Content=Ui.WithText(Ui.Grid,"Scratchpad",15),Padding=new Thickness(6,3),MinHeight=28};
        ToolTip.SetTip(_scratchToggle,"A free place to try tiles out and put a stamp together. Nothing here changes the map.");
        _scratchToggle.Click+=(_,_)=>{CreateStampScratch().IsVisible=_scratchToggle.IsChecked==true;RefreshStampScratch();};
        return _scratchToggle;
    }
    internal void RefreshStampScratch()
    {
        if(_scratchToggle!=null)_scratchToggle.IsEnabled=ScratchMapReady;
        if(_scratchPane==null)return;
        _scratchPane.IsEnabled=ScratchMapReady;
        if(!ScratchMapReady){_scratchStatus.Text="The scratchpad works with outside tiles. Open an outside map first.";return;}
        if(_scratchPane.IsVisible)ScratchRender();
    }
    private void ScratchRemember(){_scratchUndo.Push((int[,])_scratchCells.Clone());_scratchRedo.Clear();}
    private void ScratchHistory(Stack<int[,]> from,Stack<int[,]> to)
    {
        if(_scratchBusy||from.Count==0)return;to.Push(_scratchCells);_scratchCells=from.Pop();_scratchSelection=null;_scratchGrid.Chosen=null;ScratchRender();
    }
    private void ScratchDraw(PixelPoint p)
    {
        if((uint)p.X>=_scratchCells.GetLength(1)||(uint)p.Y>=_scratchCells.GetLength(0))return;
        if(_scratchErase){_scratchCells[p.Y,p.X]=-1;return;}
        int[,] ink=_brush;
        if(StampRandomActive&&StampRandomTile(p.X,p.Y) is int r)ink=new[,]{{r}};
        if(!ink.Cast<int>().All(ScratchNative)){_scratchStatus.Text="The scratchpad takes only the game's own tiles.";return;}
        for(int y=0;y<ink.GetLength(0)&&p.Y+y<_scratchCells.GetLength(0);y++)for(int x=0;x<ink.GetLength(1)&&p.X+x<_scratchCells.GetLength(1);x++)if(ink[y,x]>=0)
        {
            int tile=ink[y,x],id=ScratchRef(tile,LookArea&127);_scratchCells[p.Y+y,p.X+x]=id;
            if(!_scratchArt.ContainsKey(id)&&PictureOf(tile) is {} px)_scratchArt[id]=px;
        }
    }
    private void ScratchRender()
    {
        if(_scratchGrid==null)return;
        var missing=_scratchCells.Cast<int>().Where(t=>t>=0&&!_scratchArt.ContainsKey(t)).Distinct().ToArray();
        if(missing.Length>0&&ScratchMapReady){var drawn=GameEngine.RunFirst(()=>GameEngine.PicturesOf(missing,LookArea)).GetAwaiter().GetResult();foreach(var(t,px) in drawn.TilePictures)_scratchArt[t]=px;}
        var picture=Bitmaps.Sheet(_scratchCells.Cast<int>().Select(t=>t>=0&&_scratchArt.TryGetValue(t,out var px)?px:EmptyChip()).ToList(),_scratchCells.GetLength(1));
        if(_scratchGrid.Bitmap!=null&&_scratchGrid.Columns==_scratchCells.GetLength(1)&&_scratchGrid.Rows==_scratchCells.GetLength(0)){Bitmaps.Update(_scratchGrid.Bitmap,picture,new PixelRect(0,0,picture.Width,picture.Height));_scratchGrid.InvalidateVisual();}else{var old=_scratchGrid.Bitmap;_scratchGrid.Bitmap=Bitmaps.From(picture);old?.Dispose();}
        _scratchGrid.HoverSize=StampRandomActive?new(1,1):new(Math.Max(1,_brush.GetLength(1)),Math.Max(1,_brush.GetLength(0)));
        _scratchStatus.Text=$"{_scratchCells.GetLength(1)}x{_scratchCells.GetLength(0)} | Draw with current brush; right-drag erases. Select to copy or keep a region.";
        _scratchUndoButton.IsEnabled=_scratchUndo.Count>0;_scratchRedoButton.IsEnabled=_scratchRedo.Count>0;
    }
    private int[,] ScratchChosen()
    {
        var a=_scratchSelection is {} r?BrushWindow.Crop(_scratchCells,r):(int[,])_scratchCells.Clone();
        int l=a.GetLength(1),t=a.GetLength(0),right=-1,bottom=-1;
        for(int y=0;y<a.GetLength(0);y++)for(int x=0;x<a.GetLength(1);x++)if(a[y,x]>=0){l=Math.Min(l,x);t=Math.Min(t,y);right=Math.Max(right,x);bottom=Math.Max(bottom,y);}
        return right<0?null:BrushWindow.Crop(a,new(l,t,right-l+1,bottom-t+1));
    }
    private void ScratchImportCurrent()
    {
        if(!ScratchMapReady||_scratchBusy)return;
        var source=_selTiles is {} selection?BrushWindow.Crop(Painted,selection):_brush;
        ScratchImport(source,LookArea&127);
    }
    private void ScratchImport(int[,] source,int look)
    {
        if(!source.Cast<int>().All(ScratchNative)){_scratchStatus.Text="The scratchpad takes only the game's own tiles.";return;}
        int x0=_scratchSelection?.X??0,y0=_scratchSelection?.Y??0,w=Math.Max(_scratchCells.GetLength(1),source.GetLength(1)+x0),h=Math.Max(_scratchCells.GetLength(0),source.GetLength(0)+y0);
        if(w>64||h>64){_scratchStatus.Text="Select at most 64 × 64 tiles: the scratchpad is no bigger.";return;}
        ScratchRemember();_scratchCells=BrushWindow.Crop(_scratchCells,new(0,0,w,h));
        for(int y=0;y<source.GetLength(0);y++)for(int x=0;x<source.GetLength(1);x++)if(source[y,x]>=0)_scratchCells[y0+y,x0+x]=ScratchRef(source[y,x],look);
        _scratchSelection=new(x0,y0,source.GetLength(1),source.GetLength(0));_scratchGrid.Chosen=_scratchSelection;ScratchRender();
    }
    private async Task ScratchCopy()
    {
        if(_scratchBusy||!ScratchMapReady)return;var selected=ScratchChosen();if(selected==null){_scratchStatus.Text="Draw or select tiles first.";return;}
        _scratchBusy=true;
        try
        {
            var cp=new Clip{From=OpenKey.ToString(),Look=LookArea&127,Tiles=selected,TilesAt=new(0,0)};
            var packet=EncodeSelection(cp,selected.Cast<int>().Any(t=>t<0));string json=JsonSerializer.Serialize(packet,ClipboardJson);DecodeSelection(json);
            if(TestClipboardWrite!=null)await TestClipboardWrite(json);else{var clipboard=Clipboard??throw new InvalidOperationException("Clipboard unavailable.");await clipboard.SetValueAsync(SelectionFormat,json);await clipboard.FlushAsync();}
            _scratchStatus.Text="Copied. Ctrl+V puts it on a map.";
        }catch(Exception ex){_scratchStatus.Text="Copy failed: "+ex.Message;}finally{_scratchBusy=false;}
    }
    private async Task ScratchPaste()
    {
        if(_scratchBusy||!ScratchMapReady)return;_scratchBusy=true;int request=_request;
        try
        {
            string json=TestClipboardRead!=null?await TestClipboardRead():await (Clipboard??throw new InvalidOperationException("Clipboard unavailable.")).TryGetValueAsync(SelectionFormat);
            var (packet,clip)=DecodeSelection(json);
            if(_request!=request||!ScratchMapReady)throw new InvalidOperationException("Map changed; paste again.");
            if(clip.Tiles==null||clip.FromRoom)throw new InvalidOperationException("Copy tiles of an outside map, not room pieces or events.");
            if(packet.Game!=ClipboardGame()&&packet.Project!=ClipboardProject)throw new InvalidOperationException("Copy from this project or identical game data to preserve source art safely.");
            ScratchImport(clip.Tiles,clip.Look);
        }catch(Exception ex){_scratchStatus.Text="Paste failed: "+ex.Message;}finally{_scratchBusy=false;}
    }
    private async Task ScratchUse(bool keep)
    {
        if(_scratchBusy||!ScratchMapReady)return;var stamp=ScratchChosen();if(stamp==null){_scratchStatus.Text="Draw or select tiles first.";return;}
        if(keep&&string.IsNullOrWhiteSpace(_scratchName.Text)){_scratchStatus.Text="Give the object a name first.";return;}
        _scratchBusy=true;int request=_request;
        try
        {
            if(stamp.Cast<int>().Any(t=>t>=0&&BookMap.KeptLook(t)!=(LookArea&127))&&_open.Kind!=MapKind.Field&&(_open.Kind!=MapKind.Area||_open.Id>=128))
                throw new InvalidOperationException("This map cannot borrow source appearances. Use a compatible outdoor map.");
            var mapped=await Taken(stamp,LookArea&127,0);
            if(request!=_request||!ScratchMapReady)throw new InvalidOperationException("Map changed. Try again.");
            if(!AllowedBrush(mapped))throw new InvalidOperationException("The current map does not allow one of these tiles.");
            if(keep){string name=_scratchName.Text.Trim();DecorStep("Keep in My objects",()=>_decor.Objects.Insert(0,new DecorBook.Item{Name=name,Look=_openPicture.Look,Tiles=DecorBook.Item.Rows(mapped)}));}
            ClearSelection();ClearChoice();_placing=null;SetBrush(mapped);SetTool(PaintTool.Pencil);_scratchStatus.Text=keep?"Kept in My objects. Click the map to put it down.":"This is your stamp now. Click the map to put it down.";
        }catch(Exception ex){_scratchStatus.Text="Cannot use brush: "+ex.Message;}finally{_scratchBusy=false;}
    }
}
