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
    private readonly Panel _contextBar=new(){IsVisible=false};
    private Control[] _paintChrome;
    private readonly List<Control> _paused = new();
    private bool _committingPaint, _preparingPaint;
    private bool PaintingOnMap => Shapes is { Inline:true } || _committingPaint;
    internal Task PaintCommit = Task.CompletedTask;
    private string _lastMaterial = "Dirt path";
    private (int Shape, double Size, double Density, bool? Direct)? _lastBrush;

    private void StartPaint(string style=null, ShapeWindow previous=null,bool build=false)
    {
        HideGenerators();
        if (!TerrainTools) { SetTool(PaintTool.Terrain); return; }
        if (InRoomObjects && style != null || style is "Generate village" or "Populate enemies")
        {
            _ = ShapePaint(style);
            return;
        }
        if (Shapes!=null || _painting || _picking || !CanPaint && !InRoomObjects || EventsOn || _after || _mirrorView || _typesView) return;
        if (InRoomObjects)
        {
            int layer = Math.Max(0,_roomLayer);
            if (_openPicture == null || _roomDrawing > 0 || _pieces.Count == 0) { _state.Text="Wait for the room to finish loading."; return; }
            if (_layerHidden[layer] || _layerLocked[layer]) { _state.Text="Show and unlock this layer to paint."; return; }
            ClearSelection();
            SetTool(PaintTool.Select);
            _map.Floating=null;
        }
        var draft = Shapes = new ShapeWindow(this,inline:true,build:build,generator:style is "Wilderness" or "Polish field"?style:null);
        if(build && VanillaOnly)style=draft.Style;
        if(VanillaOnly && style=="Wilderness")style="Native field";
        if (draft.RoomCanvas) { _state.Text=""; draft.UpdateRoomCursor(); }
        else draft.ConfigurePaint(style ?? _lastMaterial, previous);
        if (!draft.RoomCanvas && style == null && draft.BrushKey == _lastMaterial && _lastBrush is {} brush)
        {
            if (draft.Shape.IsEnabled) draft.Shape.SelectedIndex = brush.Shape;
            draft._size.Value = brush.Size;
            draft._density.Value = brush.Density;
            if (draft._instant.IsVisible) draft._instant.IsChecked = brush.Direct;
        }
        _paintBar.Children[0].IsVisible=false;
        _paintBar.Children.Add(draft.PaintBar);
        if(draft.ContextBar!=null){_contextBar.Children.Add(draft.ContextBar);_contextBar.IsVisible=true;}
        _map.PaintDraft=draft.CanvasMap;
        _map.Ghost=null;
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
        if (Shapes is { Inline:true, NeedsReview:true } draft)
        {
            if (_askingDraft) return;
            _askingDraft=true;
            try { if (!await ConfirmPreview(this,"Your unapplied preview") || Shapes!=draft) return; }
            finally { _askingDraft=false; }
        }
        CancelDraft();
    }
    private bool _askingDraft;

    private void LeavePaint()
    {
        if (_committingPaint || _preparingPaint || Shapes is not { Inline:true } draft) return;
        draft.ClearBuildingPreview();
        if (draft.RoomCanvas) draft.ClearRoomPreview();
        if (!draft.AreaGenerator && !draft.BuildWorkspace && !draft.RoomCanvas)
        {
            _lastMaterial = draft.BrushKey;
            _lastBrush = (draft.Shape.SelectedIndex, draft._size.Value, draft._density.Value, draft._instant.IsChecked);
        }
        Shapes=null;
        _map.PaintDraft=null;
        _map.RoomSnap=0;
        (draft.CanvasMap.Overlay as IDisposable)?.Dispose();
        _map.HoverOffset=default;
        _paintBar.Children.Remove(draft.PaintBar);
        _contextBar.Children.Clear();_contextBar.IsVisible=false;
        _paintBar.Children[0].IsVisible=true;
        _paintHost.Children.Remove(draft.PaintPanel);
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
        if(draft.RoomCanvas && Typing(e.Source) && e.Key!=Key.Escape)return;
        if(draft.RoomCanvas && e.Key==Key.C && e.KeyModifiers==KeyModifiers.None)
        { draft.ToggleRoomCollision(); e.Handled=true; return; }
        if(draft.RoomCanvas && e.Key==Key.O && !draft.RoomEllipseAllowed)return;
        if(draft.RoomCanvas && e.Key==Key.Y && e.KeyModifiers.AsCtrl()==KeyModifiers.Control)
        { draft.RoomHistory(false); e.Handled=true; return; }
        if(e.Key==Key.Tab && _inspectorToggle.IsVisible && !Typing(e.Source)){_collapsed=!_collapsed;ArrangeWorkspace();}
        else if(e.Key==Key.Escape && Typing(e.Source)) _map.Focus();   // (out of the field; the draft stays)
        else if(e.Key==Key.Escape) _=AskCancelDraft();
        else if(e.Key==Key.Z && e.KeyModifiers.AsCtrl()==KeyModifiers.Control) draft.UndoPaint();
        else if(e.Key==Key.Y && e.KeyModifiers.AsCtrl()==KeyModifiers.Control && draft.Instant) PaintCommit=FinishPaint(true,false,true);
        else if(e.Key==Key.S && e.KeyModifiers.AsCtrl()==KeyModifiers.Control)
        {
            if(!draft.NeedsReview)_=SaveAsk();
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
        if(draft.RoomCanvas)
        {
            _preparingPaint=true;
            root.IsEnabled=false;
            bool applied=false;
            try { applied=await draft.ApplyRoomPaint(); }
            catch(Exception ex) { OnError(ex); }
            finally {root.IsEnabled=true; _preparingPaint=false;}
            if(applied) LeavePaint();
            return;
        }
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
        if(repeat && _open==node) StartPaint(draft.Style,draft,build:draft.BuildWorkspace);
    }

    internal sealed partial class ShapeWindow
    {
        internal readonly bool Inline,AreaGenerator;
        internal readonly Control PaintPanel;
        internal Control PaintBar,ContextBar;
        private StackPanel _libraryNotes;
        private ScrollViewer _libraryCount;
        internal void SetBottomLibrary(bool bottom)
        {
            if(_libraryNotes!=null)_libraryNotes.IsVisible=!bottom;
            if(_libraryCount!=null)_libraryCount.MaxHeight=bottom?40:96;
            // the brushes: three beside each other at the side, more under the map
            int across=bottom?9:3;
            if(_library==null||_library.ColumnDefinitions.Count==across)return;
            _library.ColumnDefinitions=new(string.Join(",",Enumerable.Repeat("*",across)));
            FilterLibrary();
        }
        private readonly List<ToggleButton> _modes=new();
        private Button _closePaint, _redoPaint, _savePaint, _undoPaint, _testPaint;
        internal readonly StackPanel CompactActions = new() { Orientation = Orientation.Horizontal, Spacing = 5, IsVisible = false };
        internal Button CancelPreviewButton=>_closePaint;
        private readonly TextBlock _commitHint=new(){FontSize=12,Foreground=Ui.Cream,TextWrapping=TextWrapping.Wrap};
        private readonly TextBlock _paintingWith=Head("");
        private readonly Dictionary<string,Action<bool>> _tints=new();
        internal readonly CheckBox _instant=new(){Content="Apply at once",IsChecked=true};
        internal readonly Dictionary<string,ToggleButton> _quick=new();
        internal bool NeedsReview => RoomCanvas ? RoomDirty || Drawing : Drawing || Output.Count>0 || HomeLots.Count>0 || HasDraft && !Pending.IsCompleted;
        internal bool Instant=>!RoomCanvas && _instant.IsVisible && _instant.IsChecked==true && !Refining;
        internal string MapHint=>RoomCanvas ? _roomCompare.IsChecked==true ? "Viewing the original room · Click Original again to resume painting" :
            "Drag to paint · Right-drag to reverse · Ctrl+Z undo · Enter apply · Esc cancel" :
            Building && HouseTool.SelectedIndex>=13?"Drag to build · Right-drag to remove pieces · Enter apply · Esc cancel":Building?"Click to place · Drag to size · Right-click to remove · Enter apply · Esc cancel":
            Polishing?"Look at the map · Enter apply · Esc cancel":Instant ? $"{BrushLabel} · Drag to paint · Ctrl+Z undo · Esc finish" :
            $"{BrushLabel} · Drag to add · Right-drag to subtract · Enter apply · Esc cancel";

        internal void UndoPaint()
        {
            if (RoomCanvas) { RoomHistory(true); return; }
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
                SmallDensity.Value=previous.SmallDensity.Value;LargeDensity.Value=previous.LargeDensity.Value;
                ScatterGap.Value=previous.ScatterGap.Value;ScatterLayout.SelectedIndex=previous.ScatterLayout.SelectedIndex;
                MatchObjectGround.IsChecked=previous.MatchObjectGround.IsChecked;
                BankStyle.SelectedIndex=previous.BankStyle.SelectedIndex;
                Blends.IsChecked=previous.Blends.IsChecked;
                if(previous._native==_native)MatchGround.IsChecked=previous.MatchGround.IsChecked;
                _protect.IsChecked=previous._protect.IsChecked;
                ClearSite.IsChecked=previous.ClearSite.IsChecked;KeepGround.IsChecked=previous.KeepGround.IsChecked;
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
            _instant.IsVisible=!BuildWorkspace && !AreaGenerator && (ObjectBrush || Style=="Biome brush" && Species.SelectedIndex is >=19 and <=29 or 31 || Cleaning || Finishing || Style is "Dirt path" or "Lake" or "Cliff" or "Grove" or "Meadow" or "Bushes & rocks" or "Local ground" or "Tile pattern" or "Water only");
            UpdateReview();
            _shuffle.IsVisible=!Shuffling;
            foreach(var (name,button) in _quick)
            {
                button.IsChecked=BrushKey==name;
                _tints[name](BrushKey==name);
            }
            _paintingWith.Text=(Instant?(BuildWorkspace?"Buildings  /  ":"Terrain  /  "):"Preview  /  ")+(Finishing || Cleaning?_symbols[Style].Label:AreaGenerator || BuildWorkspace?DisplayName(Style):BrushLabel);
            ToolTip.SetTip(_paintingWith,MapHint);
            _closePaint.Content=AreaGenerator?"Back":Instant?"Done":"Cancel";
            _commitHint.Text=Instant?"":
                "Preview only. Apply changes the map. Save the project afterwards.";
            ToolTip.SetTip(_undoPaint,Instant && _undo.Count==0?"Take back the last change of the map (Ctrl+Z)":"Take back the last stroke of the preview (Ctrl+Z)");
            ToolTip.SetTip(_closePaint,Instant?"Stop drawing. What you drew stays.":"Close the preview. The map stays as it was.");
            ApplyButton.IsVisible=!Instant;
            _savePaint.IsVisible=true;
            _savePaint.IsEnabled=!NeedsReview && !Drawing;
            if(_testPaint!=null)_testPaint.IsEnabled=!NeedsReview && !Drawing;
            _redoPaint.IsVisible=true;
            _redoPaint.IsEnabled=Instant && !NeedsReview && !Drawing && _w.CanUndo(false);
            _sketchRow.IsVisible=!Instant && Shape.IsVisible && !NativeBuild;
            _instant.IsEnabled=!Refining;
            for(int i=0;i<_modes.Count;i++)
            {
                _modes[i].IsChecked=Shape.SelectedIndex==i;
                _modes[i].IsEnabled=Shape.IsEnabled && Shape.IsVisible;
                _modes[i].IsVisible=!NativeBuild;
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
            _help.Text=Instant?"Let go to draw it. Ctrl+Z takes it back. With Apply at once off you see it first and can change it.":_help.Text;
            UpdateNativeGhost();
            if(_w.Shapes==this) _w.UpdateHint();
        }

        // Small samples use the selected map's actual tile art. Only the fallback
        // symbol is used for procedural brushes without a reliable native sample.
        private Control PaintThumbnail(string style, Control fallback)
        {
            int[,] stamp=null;
            if(_objects.TryGetValue(style,out var known))stamp=known;
            else if(style=="Grove")stamp=_trees.FirstOrDefault();
            else if(style=="Bushes & rocks")stamp=_shrubs.FirstOrDefault();
            else if(style is "Dirt path" && Has(198))stamp=new[,]{{159,198},{198,165}};
            else if(style is "Lake" or "Water only" && _water.Length>0)
            {
                int water=_water.Contains(717)?717:_water[0];
                stamp=new[,]{{water}};
            }
            else if(style is "Cliff" or "Hills & ramps")
                stamp=_w._openPicture.Objects.FirstOrDefault(o=>o.Kind=="Ledges & cliffs"&&o.Stamp.Length<=25)?.Stamp;
            else if(style=="Structures")
                stamp=_w._openPicture.Objects.FirstOrDefault(o=>o.Kind=="Buildings & doors"&&o.Stamp.Length<=36)?.Stamp;
            else if(style=="Meadow"&&_grass.Length>0)stamp=new[,]{{_grass[0]}};
            else if(style=="Local ground")stamp=new[,]{{_base}};
            else if(style is "3 x 3 terrain" or "Tile pattern")stamp=_w._brush;
            if(stamp==null||stamp.Length==0||stamp.Length>64||!stamp.Cast<int>().Any(Has))return fallback;
            int w=stamp.GetLength(1),h=stamp.GetLength(0);var pic=new Picture(w*16,h*16);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                if(_w._openPicture.TilePictures.TryGetValue(stamp[y,x],out var art))GameEngine.Blit(pic,art,x*16,y*16);
            return new Border{Height=32,Child=Fitted(Bitmaps.From(pic),pic.Width,pic.Height,32),HorizontalAlignment=HorizontalAlignment.Center};
        }
        private static string PaintBrushHint(string style)=>style switch
        {
            "Dirt path"=>"A path with its edges. Freehand for curves, Rectangle for a yard.",
            "Lake"=>"A pond or lake with its shore. Leave room for the shore around it.",
            "Cliff"=>"A raised plateau with cliffs around it. Draw it broad, so that the cliff face has room.",
            "Grove"=>"Scatter complete trees. Increase spacing to leave walkable gaps.",
            "Meadow"=>"Grass and small plants in this map's own look.",
            "Hills & ramps"=>"Raise or lower levels, draw terraces, or connect height with a ramp.",
            "Structures"=>"Whole buildings. Keep the ground before the door free.",
            "Bridges & tunnels"=>"Draw a bridge or a tunnel from one walkable side to the other.",
            "Local ground"=>"This map's own plain ground.",
            "Tile pattern"=>"Repeats the tiles you chose as a pattern.",
            "3 x 3 terrain"=>"Draws with the 3 × 3 block you chose and sets its edges and corners.",
            "Blend terrain"=>"Softens rough edges between grounds. The layout stays.",_=>"Draw it on the map: Freehand, Rectangle or Ellipse.",
        };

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
                    Content=new StackPanel { Spacing=2,Children={PaintThumbnail(style,symbol),new TextBlock { Text=caption,FontSize=12,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,MaxWidth=82,HorizontalAlignment=HorizontalAlignment.Center }}} };
                while(quick.RowDefinitions.Count<=_quick.Count/3)quick.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetColumn(b,_quick.Count%3);
                Grid.SetRow(b,_quick.Count/3);
                ToolTip.SetTip(b,PaintBrushHint(style));
                b.Click+=(_,_)=>PickBrush(style);
                _quick.Add(style,b);
                quick.Children.Add(b);
            }
            Add("Dirt path","Path","M3 21 C2 11 21 14 10 3 M13 21 C11 13 26 13 15 3","#edbb80");
            Add("Lake","Lake","M2 8 Q5 5 9 8 T16 8 T23 8 M2 13 Q5 10 9 13 T16 13 T23 13 M2 18 Q5 15 9 18 T16 18 T23 18","#70caff");
            Add("Blend terrain","Soften edges","M3 18L18 3M6 3V9M3 6H9M18 14V22M14 18H22","#f6ce85");
            Add("Shuffle vegetation","Shuffle plants","M2 5H7L17 19H22M17 14L22 19L17 23M2 19H7L17 5H22M17 1L22 5L17 10","#99d394");
            Add("Erase vegetation","Erase plants","M3 16L14 3L22 10L13 21H8ZM9 10L17 17M12 21H23","#9ae49e");
            Add("Reset ground","Reset ground","M3 20H21M4 12L12 4L20 12M12 4V16","#f6c883");
            Add("Cliff","Cliff","M2 5 H19 L15 11 L21 20 H2 M6 9 H10 L8 14 L12 20","#e8a786");
            Add("Grove","Grove","M12 2 L4 12 H8 L2 18 H22 L16 12 H20 Z M12 18 V23","#80d9a0");
            Add("Meadow","Meadow","M4 20 Q6 12 2 8 Q10 11 11 18 Q11 9 17 3 L15 15 L22 10 L18 20 Z","#c0db76");
            Add("Biome brush","Biome","M3 20 L2 6 L9 3 L16 6 L22 3 V18 L16 21 L9 18 Z M9 3 V18 M16 6 V21","#c3adff");
            Add("Saplings","Saplings","M12 22V10M12 14Q2 14 2 4Q12 4 12 14M12 17Q22 17 22 7Q12 7 12 17","#91dc83");
            Add("Wildflowers","Flowers","M12 22V12M12 12Q0 13 5 5Q10 0 12 9Q14 0 19 5Q24 13 12 12","#ffb4df");
            Add("Ferns","Ferns","M12 22V2M12 18L3 12M12 18L21 12M12 12L5 6M12 12L19 6","#8bd791");
            foreach(var name in NatureBrushes.Keys.Where(n=>NatureBrushes[n] is >=19 and <=26))
                Add(name,name.Replace("Dark ",""),"M3 21L12 2L21 21ZM12 9V18","#b7a2c8");
            Add("Hills & ramps","Hills / ramps","M1 20L9 5L14 12L18 8L23 20ZM6 11L9 12L12 10","#c4da89");
            Add("Waterfalls","Waterfall","M2 3H17V14L22 19H16Q13 16 10 19T3 19M6 3V14L3 16M12 4V13","#80deff");
            Add("Bridges & tunnels","Bridges","M2 8Q12 3 22 8M2 12Q12 7 22 12M4 7V16M20 7V16M8 6V10M15 6V10M2 20Q6 17 10 20T18 20","#e6b485");
            Add("Structures","Buildings","M2 11L12 2L22 11M5 9V21H19V9M10 21V14H14V21","#efab91");
            Add("Blend biomes","Regions",Ui.Blend.Data,"#83dfb0");
            Add("Bushes & rocks","Shrubs","M4 19A5 5 0 0 1 5 10A7 7 0 0 1 19 10A5 5 0 0 1 20 19ZM12 19V11M8 14L12 17L16 14","#98ca81");
            Add("Wilderness","Wild",Ui.Map.Data,"#a6de7d");
            Add("Polish field","Clean up","M10 2L12 10L20 12L12 14L10 22L8 14L1 12L8 10ZM19 1V7M16 4H22","#ffe085");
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
            ToolTip.SetTip(Original,"Shows the map as it was. Click again to see the preview.");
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
            bar.Children.Add(_undoPaint=Ui.IconButton(Ui.Undo,"Undo","Ctrl+Z",UndoPaint));
            _redoPaint=Ui.IconButton(Ui.Redo,"Redo","Ctrl+Y",()=>_w.PaintCommit=_w.FinishPaint(true,false,true));
            bar.Children.Add(_redoPaint);
            _savePaint=Ui.IconButton(Ui.Save,"Save","Save the map (Ctrl+S)",()=>_=_w.SaveAsk());
            bar.Children.Add(_savePaint);
            _testPaint=Ui.IconButton(Ui.Play,"Test play","Test play (F9). Apply or discard a preview first.",()=>{if(!NeedsReview){_w.LeavePaint();_=_w.TestPlay();}});
            bar.Children.Add(_testPaint);
            // The real review buttons live in the persistent context strip.
            cancel.MinWidth=72;ApplyButton.Name="CompactApply";
            CompactActions.Children.Add(cancel);CompactActions.Children.Add(ApplyButton);
            bar.Children.Add(CompactActions);
            PaintBar=new Border {Background=Ui.Island,Child=bar};
            _closePaint=cancel;
            tools.Children.Remove(_drawTitle);
            tools.Children.Remove(Shape);
            _sketchRow.Children.RemoveAt(0);
            tools.Children.RemoveAt(0);
            tools.Children.RemoveAt(0);
            foreach(var (name,stamp) in _objects)Add(name,DisplayName(name),Ui.Grid.Data,"#98ca81");
            if(BuildWorkspace)
            {
                tools.Children.RemoveAt(0);
                tools.Children.Remove(Material);
                tools.Children.Insert(0,NativeBuild?NativeBuildCatalog():BuildCatalog());
            }
            else if(AreaGenerator)
            {
                tools.Children.RemoveAt(0); // Paint with
                tools.Children.Remove(Material);
                tools.Children.Insert(0,Head("Generate  /  "+DisplayName(Style)));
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
            var sample=ActionButton("Pick tiles from the map",()=>{
                if (NeedsReview) { _count.Text="Apply or cancel this preview before sampling tiles."; return; }
                _w.LeavePaint();
                _w.SetTool(PaintTool.Terrain);
            });
            sample.IsVisible=!BuildWorkspace && !AreaGenerator && _w.CanTerrain;
            ToolTip.SetTip(sample,"Right-drag a 3 × 3 or 5 × 3 tile block, then drag to grow connected terrain.");
            tools.Children.Add(sample);
            tools.Margin=new Thickness(0,0,6,0);
            cancel.MinWidth=72;
            ApplyButton.Content="Apply";
            ApplyButton.MinWidth=78;
            tools.Children.Remove(_count);
            ApplyButton.Foreground=Ui.GoldInk;
            DiscardDraft=ActionButton("Discard draft",ClearDraftContents);DiscardDraft.Name="DiscardDraft";
            _placementFix=ActionButton("Clear obstructions and retry",()=>{ClearSite.IsChecked=true;Refresh();});_placementFix.IsVisible=false;
            tools.Children.Remove(_note);tools.Children.Remove(_help);
            _libraryNotes=new StackPanel{Spacing=3};
            _libraryNotes.Children.Add(_note);
            if(!BuildWorkspace){_libraryNotes.Children.Add(_help);_libraryNotes.Children.Add(_commitHint);}
            _libraryCount=new ScrollViewer{Content=_count,MaxHeight=96,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            var footer=new StackPanel{Spacing=5,Children={_placementFix,_libraryNotes,_libraryCount}};
            footer.Margin=new Thickness(0,8,0,0);
            var ribbon=NewRibbon("BrushContextRibbon");
            var keepLibrary=new HashSet<Control>();
            var oldChildren=tools.Children.ToArray();
            if(oldChildren.Length>0)keepLibrary.Add(oldChildren[0]);
            if(!BuildWorkspace&&!AreaGenerator)
            {
                keepLibrary.UnionWith(new Control[]{_categories,_filter,_pin,sample});
                foreach(var item in oldChildren.OfType<ScrollViewer>())if(item.Content==quick)
                {item.MaxHeight=double.PositiveInfinity;item.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;keepLibrary.Add(item);}
                tools.Children.Remove(Material);Material.Width=174;Material.MinHeight=32;
                ribbon.Children.Add(Material);
            }
            AddSliderPair(ribbon,tools,_dimensions,_size,146,"Brush size: [ and ]");
            AddSliderPair(ribbon,tools,_amount,_density,146,"Detail density");
            // These are the same live controls as the old inspector. Only
            // relevant controls appear as the selected brush changes.
            foreach(var c in new Control[]{BankStyle,HillTool,TerraceHeight,ContinueEdges,FallTool,CrossTool,AutoBridge,Blends,Refine,ShowSlopes,RebuildHills,BlendScope,ResetFloor,EraseKind,DarkCollection,RegionPicker})
                MoveRibbonControl(ribbon,tools,c);
            // Keep the frequently-adjusted scatter controls in a single compact row.
            if(tools.Children.Remove(_scatterControls))
            {
                var scatter=NewRibbon("ScatterContext");scatter.Margin=new Thickness(0);
                AddSliderPair(scatter,_scatterControls,_smallLabel,SmallDensity,132,"Small object density");
                AddSliderPair(scatter,_scatterControls,_largeLabel,LargeDensity,132,"Large object density");
                AddSliderPair(scatter,_scatterControls,_gapLabel,ScatterGap,115,"Minimum spacing");
                foreach(var c in _scatterControls.Children.ToArray())MoveRibbonControl(scatter,_scatterControls,c);
                _scatterControls.Children.Add(scatter);ribbon.Children.Add(_scatterControls);
            }
            if(tools.Children.Remove(_townPanel))
            {
                var building=NewRibbon("BuildingContext");building.Margin=new Thickness(0);
                foreach(var c in _townPanel.Children.ToArray())
                {
                    if(c==_homeControls){_townPanel.Children.Remove(c);building.Children.Add(ContextFlyout(c,"Interior settings…"));}
                    else MoveRibbonControl(building,_townPanel,c);
                }
                _townPanel.Children.Add(building);ribbon.Children.Add(_townPanel);
            }
            if(!AreaGenerator && tools.Children.Remove(_biomePanel))
            {
                var biome=NewRibbon("BiomeContext");biome.Margin=new Thickness(0);
                foreach(var c in _biomePanel.Children.ToArray())
                {if(c==_genPanel)continue;MoveRibbonControl(biome,_biomePanel,c);}
                _biomePanel.Children.Insert(0,biome);ribbon.Children.Add(_biomePanel);
            }
            if(tools.Children.Remove(_nativeControls))
            {
                var native=NewRibbon("NativeContext");native.Margin=new Thickness(0);
                foreach(var c in _nativeControls.Children.ToArray())
                {
                    if(c is TextBlock && c!=_nativeInfo){_nativeControls.Children.Remove(c);continue;}
                    MoveRibbonControl(native,_nativeControls,c);
                }
                _nativeControls.Children.Add(native);ribbon.Children.Add(_nativeControls);
            }
            // Complex generator and furnishing forms are intentionally still
            // available in their own side surface; ordinary paint never needs it.
            foreach(var c in tools.Children.Where(c=>!keepLibrary.Contains(c)&&c!=_biomePanel&&c!=_kitTray).ToArray())
                MoveRibbonControl(ribbon,tools,c);
            ClearSite.Content="Clear obstructions";KeepGround.Content="Keep ground";
            ToolTip.SetTip(KeepGround,"Recover underlying ground from cleared scenery; off clears to plain ground. Terrain strokes still paint their selected floor.");
            KeepGround.IsCheckedChanged+=(_,_)=>{if(ClearSite.IsChecked==true)Refresh();};
            ribbon.Children.Add(ClearSite);ribbon.Children.Add(KeepGround);
            ribbon.Children.Add(_instant);ribbon.Children.Add(DiscardDraft);
            ContextBar=new Border{Background=Ui.Island,BorderBrush=Ui.Line,BorderThickness=new Thickness(0,1,0,1),Child=ribbon};
            var libraryScroll=new ScrollViewer{Name="BrushLibraryScroll",Content=tools,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            return new Border{Padding=new Thickness(10),Background=Ui.Island,Child=new DockPanel{Children={Docked(footer,Dock.Bottom),libraryScroll}}};
        }
    }
}
