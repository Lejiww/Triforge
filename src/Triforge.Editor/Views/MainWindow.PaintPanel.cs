using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private Panel _paintHost, _paintBar;
    private Control[] _paintChrome;
    private readonly List<Control> _paused = new();
    private bool _committingPaint, _preparingPaint;
    private bool PaintingOnMap => Shapes is { Inline:true } || _committingPaint;
    internal Task PaintCommit = Task.CompletedTask;
    private string _lastMaterial = "Dirt path";

    private void StartPaint(string style=null, ShapeWindow previous=null,bool build=false)
    {
        HideGenerators();
        if (!TerrainTools) { SetTool(PaintTool.Terrain); return; }
        if (InRoomObjects || style is "Generate village" or "Populate enemies")
        {
            _ = ShapePaint(style);
            return;
        }
        if (Shapes!=null || _painting || _picking || !CanPaint || EventsOn || _after || _mirrorView || _typesView) return;
        var draft = Shapes = new ShapeWindow(this,inline:true,build:build,generator:style is "Wilderness" or "Polish field"?style:null);
        draft.ConfigurePaint(style ?? _lastMaterial, previous);
        _paintBar.Children[0].IsVisible=false;
        _paintBar.Children.Add(draft.PaintBar);
        _map.PaintDraft=draft.CanvasMap;
        _map.Ghost=null;
        _paintHost.Children[0].IsVisible=false;
        _paintHost.Children.Add(draft.PaintPanel);
        foreach(var control in _paintChrome.Where(c=>c.IsEnabled))
        {
            control.IsEnabled=false;
            _paused.Add(control);
        }
        ArrangeWorkspace();
        _map.Focus();
        _map.InvalidateVisual();
        UpdateHint();
    }

    private void CancelDraft()
    {
        bool returnToGallery=Shapes is {AreaGenerator:true};
        LeavePaint();
        if(returnToGallery && Shapes==null)ShowGenerators();
    }

    /// <summary>Esc or the window's cross on a draft: asked first when something is drawn and not on the map yet.</summary>
    private async Task AskCancelDraft()
    {
        if (!SelfTesting && Shapes is { Inline:true, Instant:false } draft && draft.Output.Count>0)
        {
            if (_askingDraft) return;
            _askingDraft=true;
            try { if (await Dialogs.Ask(this,"Throw this draft away?","What you have drawn is not on the map yet.","Throw it away","Keep drawing")!=0 || Shapes!=draft) return; }
            finally { _askingDraft=false; }
        }
        CancelDraft();
    }
    private bool _askingDraft;

    private void LeavePaint()
    {
        if (_committingPaint || _preparingPaint || Shapes is not { Inline:true } draft) return;
        draft.ClearBuildingPreview();
        if(!draft.AreaGenerator && !draft.BuildWorkspace)_lastMaterial=draft.BrushKey;
        Shapes=null;
        _map.PaintDraft=null;
        (draft.CanvasMap.Overlay as IDisposable)?.Dispose();
        _map.HoverOffset=default;
        _paintBar.Children.Remove(draft.PaintBar);
        _paintBar.Children[0].IsVisible=true;
        _paintHost.Children.Remove(draft.PaintPanel);
        _paintHost.Children[0].IsVisible=true;
        foreach(var control in _paused)control.IsEnabled=true;
        _paused.Clear();
        ArrangeWorkspace();
        draft.EndGenerator();
        _map.Focus();
        SetTool(_tool);
        _map.InvalidateVisual();
        UpdateHint();
    }

    private void PaintKey(KeyEventArgs e)
    {
        if (Shapes is not {Inline:true} draft || _committingPaint || _preparingPaint) return;
        if(e.Key==Key.Tab && _canvasFirst){_collapsed=!_collapsed;ArrangeWorkspace();}
        else if(e.Key==Key.Escape && Typing(e.Source)) _map.Focus();   // (out of the field; the draft stays)
        else if(e.Key==Key.Escape) _=AskCancelDraft();
        else if(e.Key==Key.Z && e.KeyModifiers.AsCtrl()==KeyModifiers.Control) draft.UndoPaint();
        else if(e.Key==Key.Y && e.KeyModifiers.AsCtrl()==KeyModifiers.Control && draft.Instant) PaintCommit=FinishPaint(true,false,true);
        else if(e.Key==Key.S && e.KeyModifiers.AsCtrl()==KeyModifiers.Control)
        {
            if(draft.Instant)_=SaveAsk();
            else _state.Text="Apply or cancel your draft first, then save.";
        }
        else if(Typing(e.Source))return;
        else if(e.KeyModifiers==KeyModifiers.None && e.Key is Key.OemOpenBrackets or Key.OemCloseBrackets &&
            draft._size.IsVisible && draft.Shape.IsVisible && !draft.Drawing)
            draft._size.Value=Math.Clamp(draft._size.Value+(e.Key==Key.OemOpenBrackets?-1:1),draft._size.Minimum,draft._size.Maximum);
        else if(e.Key==Key.Enter) ApplyPaint(false);
        else if(e.Key==Key.Space) _space=_map.PanKey=true;
        else if(e.Key is Key.B or Key.R or Key.O && draft.Shape.IsEnabled)
            draft.Shape.SelectedIndex=e.Key==Key.B?0:e.Key==Key.R?1:2;
        else return;
        e.Handled=true;
    }

    private void ApplyPaint(bool repeat) => PaintCommit=FinishPaint(repeat,false);

    private async Task FinishPaint(bool repeat,bool undo,bool redo=false)
    {
        if(_committingPaint || _preparingPaint || Shapes is not {Inline:true} draft)return;
        if(draft.Drawing || draft.Original.IsChecked==true)return;
        var pending=draft.Pending;
        await pending;
        if(Shapes!=draft || pending!=draft.Pending || _committingPaint || _preparingPaint || !undo && !redo && !draft.ApplyButton.IsEnabled)return;
        var node=_open;
        var root=((Panel)Content).Children[0];
        ShapeReady ready=null;
        if(!undo && !redo && !InRoomObjects)
        {
            // Refused (no room left, an event on a doorstep): the draft stays as it is drawn.
            _preparingPaint=true;
            root.IsEnabled=false;
            try { ready=await PrepareShape(draft); }
            finally { root.IsEnabled=true; _preparingPaint=false; }
            if(Shapes!=draft)return;
            if(ready==null){ _map.Focus(); return; }
        }
        LeavePaint();
        _committingPaint=true;
        root.IsEnabled=false;
        try
        {
            if(undo || redo)await UndoStep(undo);
            else await CommitShape(draft,ready);
        }
        catch(Exception ex) { OnError(ex); repeat=false; }
        finally { root.IsEnabled=true; _committingPaint=false; }
        if(repeat && _open==node) StartPaint(draft.Style,draft);
    }

    internal sealed partial class ShapeWindow
    {
        internal readonly bool Inline,AreaGenerator;
        internal readonly Control PaintPanel;
        internal Control PaintBar;
        private readonly List<ToggleButton> _modes=new();
        private Button _closePaint, _redoPaint, _savePaint;
        private readonly TextBlock _paintingWith=Head("");
        private readonly Dictionary<string,Action<bool>> _tints=new();
        internal readonly CheckBox _instant=new(){Content="Apply each stroke",IsChecked=true};
        internal readonly Dictionary<string,ToggleButton> _quick=new();
        internal bool Instant=>_instant.IsVisible && _instant.IsChecked==true && !Refining;
        internal string MapHint=>Building && HouseTool.SelectedIndex>=13?"Drag to build · Right-drag to remove pieces · Enter apply · Esc cancel":Building?"Click to place · Drag to size · Right-click to remove · Enter apply · Esc cancel":
            Polishing?"Review the field · Enter apply · Esc cancel":Instant ? $"{BrushLabel} · Drag to paint · Ctrl+Z undo · Esc finish" :
            $"{BrushLabel} · Drag to add · Right-drag to subtract · Enter apply · Esc cancel";

        internal void UndoPaint()
        {
            if(_undo.Count>0 || !Instant) UndoMask();
            else _w.PaintCommit=_w.FinishPaint(true,true);
        }

        internal void ConfigurePaint(string style,ShapeWindow previous)
        {
            SamplesReady=PrepareSamples(previous);
            if(!BuildWorkspace && !AreaGenerator && NatureBrushes.ContainsKey(style) && CanPick(style))PickBrush(style);
            else if(_styles.Contains(style))Material.SelectedItem=style;
            if(previous!=null)
            {
                if(style=="Biome brush")
                {
                    DarkCollection.SelectedIndex=previous.DarkCollection.SelectedIndex;
                    Species.SelectedIndex=previous.Species.SelectedIndex;
                    GrovePicker.SelectedIndex=previous.GrovePicker.SelectedIndex;
                    ReplaceCover.IsChecked=previous.ReplaceCover.IsChecked;
                    ClosePlanting.IsChecked=previous.ClosePlanting.IsChecked;
                }
                BlendScope.SelectedIndex=previous.BlendScope.SelectedIndex;
                ResetFloor.SelectedIndex=previous.ResetFloor.SelectedIndex;
                EraseKind.SelectedIndex=previous.EraseKind.SelectedIndex;
                _instant.IsChecked=previous._instant.IsChecked;
                Shape.SelectedIndex=previous.Shape.SelectedIndex;
                _size.Value=previous._size.Value;
                _density.Value=previous._density.Value;
                BankStyle.SelectedIndex=previous.BankStyle.SelectedIndex;
                Blends.IsChecked=previous.Blends.IsChecked;
                _protect.IsChecked=previous._protect.IsChecked;
                AutoBridge.IsChecked=previous.AutoBridge.IsChecked;
                _seed=previous._seed+(Shuffling?1:0);
            }
            UpdatePaintPanel();
        }

        internal Button RerollDraft,PreviousDraft;
        internal readonly ToggleButton Original=new(){Content="Original",MinHeight=36};
        private int _rollIndex;
        private int _shownWidth=-1;
        private void ShowEdited()
        {
            if(Original.IsChecked==true)Original.IsChecked=false;
        }
        private void UpdateReview()
        {
            if(!Inline || RerollDraft==null)return;
            bool draft=!Instant && (Cleaning || Finishing);
            bool ready=draft && !Drawing && _mask.Count>0;
            if(!ready)ShowEdited();
            Original.IsVisible=draft;
            Original.IsEnabled=ready && Output.Count>0;
            PreviousDraft.IsVisible=RerollDraft.IsVisible=Shuffling && draft;
            PreviousDraft.IsEnabled=ready && _rollIndex>0;
            RerollDraft.IsEnabled=ready;
        }
        private void RollDraft(int delta)
        {
            if(!Shuffling || Drawing || _mask.Count==0 || _rollIndex+delta<0)return;
            _rollIndex+=delta;
            _seed+=delta;
            Refresh();
        }
        private void UpdatePaintPanel()
        {
            _instant.IsVisible=Style=="Biome brush" && Species.SelectedIndex is 27 or 28 or 29 or 31 || Cleaning || Finishing || Style is "Dirt path" or "Lake" or "Cliff" or "Grove" or "Meadow" or "Bushes & rocks" or "Local ground" or "Tile pattern" or "Water only";
            UpdateReview();
            _shuffle.IsVisible=!Shuffling;
            foreach(var (name,button) in _quick)
            {
                button.IsChecked=BrushKey==name;
                _tints[name](BrushKey==name);
            }
            _paintingWith.Text=Finishing || Cleaning?_symbols[Style].Label:AreaGenerator || BuildWorkspace?Style:(Instant?"Direct  /  ":"Draft  /  ")+BrushLabel;
            ToolTip.SetTip(_paintingWith,MapHint);
            _closePaint.Content=Instant?"Done":"Cancel";
            ApplyButton.IsVisible=!Instant;
            _savePaint.IsVisible=Instant;
            _redoPaint.IsVisible=Instant;
            _redoPaint.IsEnabled=_w.CanUndo(false);
            _sketchRow.IsVisible=!Instant && Shape.IsVisible;
            _instant.IsEnabled=!Refining;
            for(int i=0;i<_modes.Count;i++)
            {
                _modes[i].IsChecked=Shape.SelectedIndex==i;
                _modes[i].IsEnabled=Shape.IsEnabled && Shape.IsVisible;
            }
            int width=Shape.IsVisible && _size.IsVisible?(int)_size.Value:0;
            if(_modes.Count>0 && width!=_shownWidth)
            {
                _shownWidth=width;
                _modes[0].Content=Ui.WithText(Ui.Pencil,width>0?$"Freehand · {width}":"Freehand");
                ToolTip.SetTip(_modes[0],"Freehand (B). Use [ and ] to change the stroke width.");
            }
            if(_w.Shapes==this)
            {
                int n=Shape.SelectedIndex==0 && _size.IsVisible?(int)_size.Value:1;
                _w._statusBrush.Text=n>1?$"{n} tiles":Shape.SelectedItem as string;
                _w._map.HoverSize=new PixelSize(n,n);
                _w._map.HoverOffset=new PixelPoint(-n/2,-n/2);
                _w._map.InvalidateVisual();
            }
            _help.Text=Instant?"Release to apply. Ctrl+Z undoes a stroke. Turn off Apply each stroke to work in a draft.":_help.Text;
            if(_w.Shapes==this) _w.UpdateHint();
        }

        private Control BuildPaintPanel(StackPanel tools,Button cancel)
        {
            var quick=new Grid { ColumnDefinitions=new("*,*,*"),RowDefinitions=new("Auto,Auto,Auto,Auto,Auto,Auto") };
            void Add(string style,string caption,string path,string color)
            {
                if(!CanPick(style))return;
                _symbols[style]=(path,caption);
                var tint=new SolidColorBrush(Color.Parse(color));
                var symbol=Ui.Icon((path,true),20,tint);
                _tints[style]=active=>tint.Color=Color.Parse(active?"#34202a":color);
                var b=new ToggleButton { HorizontalAlignment=HorizontalAlignment.Stretch,
                    HorizontalContentAlignment=HorizontalAlignment.Center,Margin=new Thickness(2),Padding=new Thickness(2,5),
                    Content=new StackPanel { Spacing=2,Children={symbol,new TextBlock { Text=caption,FontSize=12,HorizontalAlignment=HorizontalAlignment.Center }}} };
                Grid.SetColumn(b,_quick.Count%3);
                Grid.SetRow(b,_quick.Count/3);
                ToolTip.SetTip(b,style);
                b.Click+=(_,_)=>PickBrush(style);
                _quick.Add(style,b);
                quick.Children.Add(b);
            }
            Add("Dirt path","Path","M3 21 C2 11 21 14 10 3 M13 21 C11 13 26 13 15 3","#edbb80");
            Add("Lake","Lake","M2 8 Q5 5 9 8 T16 8 T23 8 M2 13 Q5 10 9 13 T16 13 T23 13 M2 18 Q5 15 9 18 T16 18 T23 18","#70caff");
            Add("Blend terrain","Blend","M3 18L18 3M6 3V9M3 6H9M18 14V22M14 18H22","#f6ce85");
            Add("Shuffle vegetation","Shuffle","M2 5H7L17 19H22M17 14L22 19L17 23M2 19H7L17 5H22M17 1L22 5L17 10","#99d394");
            Add("Erase vegetation","Erase plants","M3 16L14 3L22 10L13 21H8ZM9 10L17 17M12 21H23","#9ae49e");
            Add("Reset ground","Reset ground","M3 20H21M4 12L12 4L20 12M12 4V16","#f6c883");
            Add("Cliff","Cliff","M2 5 H19 L15 11 L21 20 H2 M6 9 H10 L8 14 L12 20","#e8a786");
            Add("Grove","Grove","M12 2 L4 12 H8 L2 18 H22 L16 12 H20 Z M12 18 V23","#80d9a0");
            Add("Meadow","Meadow","M4 20 Q6 12 2 8 Q10 11 11 18 Q11 9 17 3 L15 15 L22 10 L18 20 Z","#c0db76");
            Add("Biome brush","Biome","M3 20 L2 6 L9 3 L16 6 L22 3 V18 L16 21 L9 18 Z M9 3 V18 M16 6 V21","#c3adff");
            Add("Saplings","Saplings","M12 22V10M12 14Q2 14 2 4Q12 4 12 14M12 17Q22 17 22 7Q12 7 12 17","#91dc83");
            Add("Wildflowers","Flowers","M12 22V12M12 12Q0 13 5 5Q10 0 12 9Q14 0 19 5Q24 13 12 12","#ffb4df");
            Add("Ferns","Ferns","M12 22V2M12 18L3 12M12 18L21 12M12 12L5 6M12 12L19 6","#8bd791");
            Add("Hills & ramps","Hills / ramps","M1 20L9 5L14 12L18 8L23 20ZM6 11L9 12L12 10","#c4da89");
            Add("Waterfalls","Falls","M2 3H17V14L22 19H16Q13 16 10 19T3 19M6 3V14L3 16M12 4V13","#80deff");
            Add("Bridges & tunnels","Crossings","M2 8Q12 3 22 8M2 12Q12 7 22 12M4 7V16M20 7V16M8 6V10M15 6V10M2 20Q6 17 10 20T18 20","#e6b485");
            Add("Structures","Buildings","M2 11L12 2L22 11M5 9V21H19V9M10 21V14H14V21","#efab91");
            Add("Blend biomes","Regions",Ui.Blend.Data,"#83dfb0");
            Add("Bushes & rocks","Shrubs","M4 19A5 5 0 0 1 5 10A7 7 0 0 1 19 10A5 5 0 0 1 20 19ZM12 19V11M8 14L12 17L16 14","#98ca81");
            Add("Wilderness","Wild",Ui.Map.Data,"#a6de7d");
            Add("Polish field","Polish","M10 2L12 10L20 12L12 14L10 22L8 14L1 12L8 10ZM19 1V7M16 4H22","#ffe085");
            Add("Local ground","Ground",Ui.LayerLower.Data,"#c9bb85");
            Add("Water only","Water",Ui.Blend.Data,"#70caff");
            Add("3 × 3 terrain","Edges",Ui.Grid.Data,"#ccacff");
            Add("Tile pattern","Pattern",Ui.Grid.Data,"#ccacff");
            var bar=new WrapPanel { ItemSpacing=6,LineSpacing=4,Margin=new Thickness(10,6) };
            _paintingWith.VerticalAlignment=VerticalAlignment.Center;
            _paintingWith.MaxWidth=170;
            _paintingWith.TextTrimming=TextTrimming.CharacterEllipsis;
            bar.Children.Add(_paintingWith);
            void Mode(int index,(string,bool) icon,string name)
            {
                var b=new ToggleButton { Content=Ui.WithText(icon,name),MinHeight=36 };
                b.Click+=(_,_)=>{Shape.SelectedIndex=index;b.IsChecked=true;_w._map.Focus();};
                bar.Children.Add(b);
                _modes.Add(b);
            }
            Mode(0,Ui.Pencil,"Freehand");
            Mode(1,Ui.Rectangle,"Rectangle");
            Mode(2,Ui.Ellipse,"Ellipse");
            bar.Children.Add(Original);
            ToolTip.SetTip(Original,"Compare the draft with the original map. Click again to return to the preview.");
            Original.IsCheckedChanged+=(_,_)=>{
                if(_w.Shapes!=this)return;
                bool original=Original.IsChecked==true;
                _w._map.PaintDraft=original?null:CanvasMap;
                _w._map.InvalidateVisual();
                ApplyButton.IsEnabled=!original && Output.Count>0 && !Drawing;
                _w._map.Focus();
            };
            bar.Children.Add(PreviousDraft=ActionButton("Previous",()=>RollDraft(-1)));
            bar.Children.Add(RerollDraft=ActionButton("Reroll",()=>RollDraft(1)));
            bar.Children.Add(Ui.IconButton(Ui.Undo,"Undo","Ctrl+Z",UndoPaint));
            _redoPaint=Ui.IconButton(Ui.Redo,"Redo","Ctrl+Y",()=>_w.PaintCommit=_w.FinishPaint(true,false,true));
            bar.Children.Add(_redoPaint);
            _savePaint=Ui.IconButton(Ui.Save,"Save","Save the map (Ctrl+S)",()=>_=_w.SaveAsk());
            bar.Children.Add(_savePaint);
            bar.Children.Add(ActionButton("−",()=>_w.StepZoom(-1)));
            bar.Children.Add(ActionButton("+",()=>_w.StepZoom(1)));
            bar.Children.Add(Ui.IconButton(Ui.Grid,"Grid","Toggle grid",()=>_w.SetGrid(!_w._gridChosen)));
            PaintBar=new Border {Background=Ui.Island,Child=bar};
            _closePaint=cancel;
            tools.Children.Remove(_drawTitle);
            tools.Children.Remove(Shape);
            _sketchRow.Children.RemoveAt(0);
            tools.Children.RemoveAt(0);
            tools.Children.RemoveAt(0);
            if(BuildWorkspace)
            {
                tools.Children.RemoveAt(0);
                tools.Children.Remove(Material);
                tools.Children.Insert(0,BuildCatalog());
            }
            else if(AreaGenerator)
            {
                tools.Children.RemoveAt(0); // Paint with
                tools.Children.Remove(Material);
                tools.Children.Insert(0,Head("Generate  /  "+Style));
            }
            else LibraryControls(tools,quick);
            ToolTip.SetTip(_instant,"On applies when you release. Off lets you combine strokes and right-drag to subtract before Apply.");
            _instant.IsCheckedChanged+=(_,_)=>{
                if(_instant.IsChecked==true && _undo.Count>0)
                {
                    _instant.IsChecked=false;
                    _count.Text="Apply or clear your draft before switching to single strokes.";
                    return;
                }
                Settings();
            };
            _instant.IsVisible=false;
            var sample=ActionButton("Sample tiles from map",()=>{
                _w.LeavePaint();
                _w.SetTool(PaintTool.Terrain);
            });
            sample.IsVisible=!BuildWorkspace && !AreaGenerator && _w.CanTerrain;
            ToolTip.SetTip(sample,"Right-drag a 3 × 3 or 5 × 3 tile block, then drag to grow connected terrain.");
            tools.Children.Add(sample);
            tools.Margin=new Thickness(0,0,6,0);
            cancel.MinWidth=102;
            ApplyButton.Content="Apply";
            ApplyButton.MinWidth=138;
            tools.Children.Remove(_count);
            ApplyButton.Foreground=Ui.GoldInk;
            var footer=new StackPanel{Spacing=5,Children={_instant,new ScrollViewer{Content=_count,MaxHeight=96,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},Row(cancel,ApplyButton)}};
            footer.Margin=new Thickness(0,8,0,0);
            return new Border { Width=304,Padding=new Thickness(10),Background=Ui.Island,Child=new DockPanel {
                Children={ Docked(footer,Dock.Bottom), new ScrollViewer { Content=tools,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled } }
            }};
        }
    }
}
