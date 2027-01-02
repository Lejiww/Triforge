using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class OverviewPanel
    {
        internal readonly ToggleButton StampTiles = new() { Content = Ui.WithText(Ui.Pencil,"Pencil (B)"), Name = "OverviewStampTiles" };
        internal readonly ToggleButton EraseWorldTiles = new() { Content = Ui.WithText(Ui.Eraser,"Erase (E)"),Name="OverviewEraseTiles" };
        internal readonly ToggleButton SampleWorldTiles = new() { Content = Ui.WithText(s_pickIcon,"Pick (I)"),Name="OverviewSampleTiles" };
        internal readonly ToggleButton SelectWorldTiles = new() { Content = Ui.WithText(Ui.Marquee,"Select (V)"),Name="OverviewSelectTiles",IsChecked=true };
        internal readonly ComboBox TileScope = new() { ItemsSource = new[] { "Selected map", "All visible maps" }, SelectedIndex = 0, Width = 152 };
        private readonly Slider _eraseWidth = new(){Minimum=1,Maximum=11,Value=1,TickFrequency=2,IsSnapToTickEnabled=true,Width=92};
        private readonly TextBlock _eraseSize=Note("1 tile");
        private StackPanel _eraseOptions;
        private readonly Image _brushImage=new(){Width=48,Height=36,Stretch=Stretch.Uniform};
        private readonly TextBlock _brushText=Note("Choose tiles, or pick them from a map (I)");
        private int[,] _overviewBrush;
        private int _brushLook,_brushSet,_brushVersion;
        internal Task BrushPreview=Task.CompletedTask;
        internal int DirectMode {get;private set;}
        internal bool DirectTileMode=>DirectMode!=0;
        private bool _choosingWorldMode;
        private bool _sampling;
        private Sheet _sampleSheet;
        private PixelPoint _sampleStart,_sampleEnd;
        private PixelPoint? _hover;
        private Step _tileStroke;
        private Sheet _tileScope;
        private PixelPoint _lastTile;
        private readonly Dictionary<int, int[,]> _worldBrushes = new();
        private readonly Dictionary<int,string> _tileBlocked=new();
        private readonly HashSet<Sheet> _tileTouched = new();
        private readonly Dictionary<PixelPoint,int> _strokePreview=new();
        private readonly Dictionary<int,WriteableBitmap> _previewGraphics=new();
        internal Task TileCommit = Task.CompletedTask;
        internal Task WorldHistory=Task.CompletedTask;
        internal TileLibraryWindow WorldTileLibrary;

        private void AddTilePainting(Panel bar)
        {
            var choose=ActionButton("Choose tiles…",()=>BrushPreview=ChooseWorldBrush());choose.Name="OverviewChooseTile";
            var useMap=ActionButton("Tiles from the Map page",ImportMapBrush);useMap.Name="OverviewImportBrush";
            var undo=Ui.IconButton(Ui.Undo,"Undo","Undo the whole last edit (Ctrl+Z)",()=>WorldHistory=History(true));undo.Name="OverviewUndo";
            var redo=Ui.IconButton(Ui.Redo,"Redo","Redo the whole last edit (Ctrl+Y)",()=>WorldHistory=History(false));redo.Name="OverviewRedo";
            ToolTip.SetTip(StampTiles,"Draw the chosen tiles on any map of the world. One drag is one step for Undo, even over several maps.");
            ToolTip.SetTip(SampleWorldTiles,"Drag over any map to pick its tiles, then draw with them.");
            ToolTip.SetTip(EraseWorldTiles,"Puts each map's usual ground back. Only the ground layer changes.");
            ToolTip.SetTip(TileScope,"Selected map: nothing outside it changes. All visible maps: you can draw over the borders.");
            ToolTip.SetTip(_eraseWidth,"Eraser diameter; [ or ] adjusts size.");
            var sizeRow=_eraseOptions=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,VerticalAlignment=VerticalAlignment.Center,Children={_eraseSize,_eraseWidth},IsVisible=false};
            _eraseWidth.ValueChanged+=(_,_)=>{_eraseSize.Text=$"{_eraseWidth.Value:0} tiles";View.InvalidateVisual();};
            foreach(var (b,mode) in new[]{(SelectWorldTiles,0),(StampTiles,1),(EraseWorldTiles,2),(SampleWorldTiles,3)})
            {
                b.IsCheckedChanged+=(_,_)=>{if(_choosingWorldMode)return;if(b.IsChecked==true)SetWorldMode(mode);else if(DirectMode==mode)SetWorldMode(0);sizeRow.IsVisible=DirectMode==2;};
                bar.Children.Add(b);
            }
            bar.Children.Add(choose);bar.Children.Add(useMap);
            RenderOptions.SetBitmapInterpolationMode(_brushImage,BitmapInterpolationMode.None);
            bar.Children.Add(new Border{Background=Ui.Island2,CornerRadius=new CornerRadius(5),Padding=new Thickness(5),Child=new StackPanel{Orientation=Orientation.Horizontal,Spacing=5,Children={_brushImage,_brushText}}});
            bar.Children.Add(TileScope);bar.Children.Add(sizeRow);bar.Children.Add(undo);bar.Children.Add(redo);
            bar.Children.Add(Ui.IconButton(Ui.Save,"Save","Save world changes into the current project (Ctrl+S)",()=>_=_owner.SaveAsk()));
            View.DrawGuide=DrawDirectEdits;
            View.DirectHover=p=>{_hover=p;View.InvalidateVisual();};
            View.RequestContext=OpenWorldContext;
            DetachedFromVisualTree+=(_,_)=>{++_brushVersion;foreach(var img in _previewGraphics.Values)img.Dispose();_previewGraphics.Clear();(_brushImage.Source as IDisposable)?.Dispose();_brushImage.Source=null;};
            ImportMapBrush();
        }

        private void ImportMapBrush()
        {
            if (_owner.OpenPaints && _owner._open!=null)
            {
                int look=_owner.LookArea&127,set=_owner._open.Kind==MapKind.Field?_owner._project.Map(_owner._open.Id)?.Tileset??0:0;
                SetOverviewBrush(_owner._brush,look,set,"From the Map page");
            }
            else _status.Text="Choose tiles, or pick them from an outside map here (I).";
        }
        private async Task ChooseWorldBrush()
        {
            if(WorldTileLibrary!=null || _owner.TileLibrary!=null || !TileCommit.IsCompleted)return;
            var result=WorldTileLibrary=new TileLibraryWindow(_owner,entry=>{
                SetOverviewBrush(entry.Tiles,entry.Look,0,entry.Label);SetWorldMode(1);
                if(View.World?.Maps.FirstOrDefault(m=>m==View.Selected) is { } map)View.Select(map,false);
            });
            try{await result.ShowDialog(_owner);}finally{WorldTileLibrary=null;}
        }
        internal void SetOverviewBrush(int[,] brush,int look,int tileset,string title)
        {
            if(brush==null || brush.Length==0 || brush.Cast<int>().All(t=>t<0))return;
            _overviewBrush=(int[,])brush.Clone();_brushLook=look&127;_brushSet=tileset;
            _brushText.Text=$"{brush.GetLength(1)} × {brush.GetLength(0)} • {title.Split('•','·')[0].Trim()}";
            _brushText.MaxWidth=180;ToolTip.SetTip(_brushImage,title);
            BrushPreview=DrawBrushPreview();
        }
        private async Task DrawBrushPreview()
        {
            int version=++_brushVersion;var brush=_overviewBrush;int look=_brushLook;
            if(brush==null)return;
            try
            {
                var pixels=await GameEngine.Run(()=>brush.Cast<int>().Where(t=>t>=0).Distinct().Where(t=>BookMap.GameTile(t)<_owner._tiles.GameCount)
                    .ToDictionary(t=>t,t=>SurfaceRecipe.LocalTile(t>=BookMap.KeptBase?BookMap.KeptLook(t):look,BookMap.GameTile(t))));
                if(version!=_brushVersion)return;
                foreach(var p in _previewGraphics.Values)p.Dispose();_previewGraphics.Clear();
                var image=new Picture(brush.GetLength(1)*16,brush.GetLength(0)*16);
                foreach(var (t,px) in pixels){if(px==null)continue;var tile=new Picture(16,16);GameEngine.Blit(tile,px,0,0);int key=t>=BookMap.KeptBase?t:BookMap.Keep(look,t);if(!_previewGraphics.ContainsKey(key))_previewGraphics[key]=Bitmaps.From(tile);}
                for(int y=0;y<brush.GetLength(0);y++)for(int x=0;x<brush.GetLength(1);x++)
                    if(pixels.TryGetValue(brush[y,x],out var px)&&px!=null)GameEngine.Blit(image,px,x*16,y*16);
                var old=_brushImage.Source;_brushImage.Source=Bitmaps.From(image);(old as IDisposable)?.Dispose();View.InvalidateVisual();
            }
            catch(Exception e){if(version==_brushVersion)_status.Text="Brush is ready; preview unavailable: "+e.Message;}
        }
        internal void SetWorldMode(int mode)
        {
            if(_choosingWorldMode)return;
            _choosingWorldMode=true;
            try
            {
                FinishWorldTiles();_sampling=false;_sampleSheet=null;DirectMode=mode;
                SelectWorldTiles.IsChecked=mode==0;StampTiles.IsChecked=mode==1;EraseWorldTiles.IsChecked=mode==2;SampleWorldTiles.IsChecked=mode==3;
                if(_eraseOptions!=null)_eraseOptions.IsVisible=mode==2;
                if(mode!=0)
                {
                    MoveMaps.IsChecked=false;View.BeginStroke=BeginWorldTiles;View.DragStroke=PaintWorldTiles;View.EndStroke=FinishWorldTiles;
                }
                else{View.BeginStroke=null;View.DragStroke=null;View.EndStroke=null;}
                _status.Text=mode switch {1=>"Draw on the maps. Choose tiles or pick some from a map. All visible maps lets you draw over borders.",2=>"Erase to each map's ordinary ground. Drag a stroke, Ctrl+Z restores it.",3=>"Drag over the tiles you want. Then draw with them.",_=>"Select a map or right-click for map actions. Middle-drag pans; wheel zooms."};
                View.InvalidateVisual();
            }
            finally{_choosingWorldMode=false;}
        }
        internal bool DirectKey(Avalonia.Input.Key key)
        {
            if(key==Avalonia.Input.Key.B)SetWorldMode(1);
            else if(key==Avalonia.Input.Key.E)SetWorldMode(2);
            else if(key==Avalonia.Input.Key.I)SetWorldMode(3);
            else if(key==Avalonia.Input.Key.V)SetWorldMode(0);
            else if(DirectMode==2&&key is Avalonia.Input.Key.OemOpenBrackets or Avalonia.Input.Key.OemCloseBrackets)_eraseWidth.Value=Math.Clamp(_eraseWidth.Value+(key==Avalonia.Input.Key.OemOpenBrackets?-2:2),1,11);
            else return false;return true;
        }
        internal bool BeginWorldTiles(PixelPoint p, bool right)
        {
            if (!DirectTileMode || right || View.Moving || !TileCommit.IsCompleted || _tileStroke != null) return false;
            if (_owner.Shapes != null || _owner._painting || _owner._gate.CurrentCount == 0 || _owner._worldBroken)
            { _status.Text = "Finish the current edit and check the project data before painting."; return true; }
            if(DirectMode==3)
            {
                _sampleSheet=SheetAt(p.X,p.Y);if(_sampleSheet==null)return false;
                _sampling=true;_sampleStart=_sampleEnd=p;View.Select(_sampleSheet,false);View.InvalidateVisual();return true;
            }
            if(DirectMode==1&&_overviewBrush==null){_status.Text="Choose tiles first, or pick them from a map (I).";return true;}
            _tileScope = TileScope.SelectedIndex == 0 ? View.Selected ?? SheetAt(p.X, p.Y) : null;
            if (TileScope.SelectedIndex == 0 && _tileScope == null)
            { _status.Text = "Select a map before painting with Selected map scope."; return true; }
            _worldBrushes.Clear();_tileBlocked.Clear(); _tileTouched.Clear();_strokePreview.Clear();
            _tileStroke = _owner.Begin("World Overview tile stroke", Array.Empty<string>(), MapNode.None, session:false);
            _tileStroke.RedrawTerrain=true;_owner._painting=true;_lastTile=p;
            PaintWorldPoint(p);return true;
        }

        private static int KeyOf(Sheet sheet) => sheet.Node.Kind == MapKind.Field ? FieldKey(sheet.Id) : sheet.Id;
        private Sheet SheetAt(double x, double y) => View.World?.Maps.FirstOrDefault(s =>
            x >= s.Box.Left && x < s.Box.Right && y >= s.Box.Top && y < s.Box.Bottom);
        private int[,] Tiles(Sheet sheet)
        {
            int key=KeyOf(sheet);if(!_owner._work.TryGetValue(key,out var t))_owner._work[key]=t=_owner.LoadTiles(key);return t;
        }
        private (int look,int set) SourceOf(Sheet sheet)=>sheet.Node.Kind==MapKind.Field?(_owner._project.Map(sheet.Id).Look,_owner._project.Map(sheet.Id).Tileset):(sheet.Id,0);
        internal void PaintWorldTiles(PixelPoint p)
        {
            if(_sampling)
            {
                _sampleEnd=new(Math.Clamp(p.X,(int)_sampleSheet.Box.Left,Math.Min((int)_sampleSheet.Box.Right-1,_sampleStart.X+63)),Math.Clamp(p.Y,(int)_sampleSheet.Box.Top,Math.Min((int)_sampleSheet.Box.Bottom-1,_sampleStart.Y+63)));
                _sampleEnd=new(Math.Max(_sampleStart.X-63,_sampleEnd.X),Math.Max(_sampleStart.Y-63,_sampleEnd.Y));View.InvalidateVisual();return;
            }
            if (_tileStroke == null) return;
            foreach(var at in LineCells(_lastTile,p).Skip(1))PaintWorldPoint(at);_lastTile=p;
        }
        private void PaintWorldPoint(PixelPoint p)
        {
            bool erase=DirectMode==2;int size=(int)_eraseWidth.Value;
            int height=erase?size:_overviewBrush.GetLength(0),width=erase?size:_overviewBrush.GetLength(1);
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                var at=new PixelPoint(p.X+x-(erase?size/2:0),p.Y+y-(erase?size/2:0));
                var sheet=SheetAt(at.X,at.Y);
                if(sheet?.Node?.Kind is not (MapKind.Area or MapKind.Field) || _tileScope!=null&&sheet!=_tileScope)continue;
                int key=KeyOf(sheet);var tiles=Tiles(sheet);
                if(_tileBlocked.ContainsKey(key))continue;
                if(!_worldBrushes.TryGetValue(key,out var brush))
                {
                    try{_worldBrushes[key]=brush=erase?new[,]{{_owner.GroundOf(key)}}:_owner.BrushForMap(key,_overviewBrush,_brushLook,_brushSet);}
                    catch(Exception e){_tileBlocked[key]=e.Message;continue;}
                }
                int tile=erase?brush[0,0]:brush[y,x];if(tile<0)continue;
                int tx=at.X-(int)sheet.Box.X,ty=at.Y-(int)sheet.Box.Y;
                if((uint)tx>=tiles.GetLength(1)||(uint)ty>=tiles.GetLength(0) || tiles[ty,tx]==tile)continue;
                string part=$"tiles:{key}";if(!_tileStroke.Before.ContainsKey(part))_tileStroke.Before[part]=tiles.Clone();
                string depth=$"{key}/0/{tiles.GetLength(1)}/{tiles.GetLength(0)}";
                if(_owner._decor.Depth.TryGetValue(depth,out var marks) && marks.ContainsKey((ty<<16)|tx))
                {if(!_tileStroke.Before.ContainsKey("decor"))_tileStroke.Before["decor"]=_owner.Capture("decor");marks.Remove((ty<<16)|tx);if(marks.Count==0)_owner._decor.Depth.Remove(depth);}
                tiles[ty,tx]=tile;_tileTouched.Add(sheet);_strokePreview[at]=tile;_owner._drawn.Remove(DrawnKey(key));
            }
            _status.Text=$"Editing {_tileTouched.Count} map(s) • {_strokePreview.Count} tiles • release to apply"+(_tileBlocked.Count>0?$" • {_tileBlocked.Count} incompatible maps skipped: {_tileBlocked.Values.First()}":"");View.InvalidateVisual();
        }
        private void FinishSample()
        {
            var s=_sampleSheet;_sampling=false;_sampleSheet=null;
            if(s==null)return;var a=_sampleStart;var b=_sampleEnd;var tiles=Tiles(s);
            int x=(int)Math.Min(a.X,b.X)-(int)s.Box.X,y=(int)Math.Min(a.Y,b.Y)-(int)s.Box.Y;
            var stamp=new int[Math.Abs(a.Y-b.Y)+1,Math.Abs(a.X-b.X)+1];
            for(int j=0;j<stamp.GetLength(0);j++)for(int i=0;i<stamp.GetLength(1);i++)stamp[j,i]=tiles[y+j,x+i];
            var source=SourceOf(s);SetOverviewBrush(stamp,source.look,source.set,"Picked from "+s.Title);SetWorldMode(1);
        }
        internal void FinishWorldTiles()
        {
            if(_sampling){FinishSample();return;}
            if (_tileStroke == null) return;
            var step = _tileStroke; _tileStroke = null;
            var touched = _tileTouched.ToArray();int skipped=_tileBlocked.Count;
            _owner._painting = false;
            TileCommit = Commit();
            async Task Commit()
            {
                if(touched.Length==0){_owner.Discard(step);_strokePreview.Clear();View.InvalidateVisual();if(skipped>0)_status.Text="No compatible map changed: "+_tileBlocked.Values.First();return;}
                try
                {
                    foreach (var sheet in touched)
                    {
                        int key = KeyOf(sheet); _owner.StoreTiles(key, _owner._work[key]);
                        step.Maps.Add(DrawnKey(key));
                    }
                    _owner.End(step);
                }
                catch (Exception e)
                {
                    await _owner.Revert(step);_strokePreview.Clear();View.InvalidateVisual();
                    _status.Text = "Tile stroke restored: " + e.Message;
                    return;
                }
                try
                {
                    int version = _version;
                    if(touched.Any(s=>s.Node==_owner._open))
                    {var offset=_owner._mapScroll.Offset;await _owner.Open(_owner._open);_owner._mapScroll.Offset=offset;}
                    foreach (var sheet in touched)
                    {
                        if(version!=_version)break;
                        var (art, mask) = await _read(sheet);
                        if (version != _version) break;
                        sheet.Release(); sheet.Image = Bitmaps.From(art); sheet.Mask = Bitmaps.From(mask); sheet.Coverage = mask;
                    }
                    if(version==_version && View.World?.Grid==true)
                    {foreach(var m in View.World.Maps){m.Seams.Clear();m.Bridges.Clear();m.Warnings.RemoveAll(w=>w.StartsWith("No clear edge tiles"));}foreach(var m in View.World.Maps)foreach(var b in View.World.Maps)m.CheckSeam(b);Inspect();}
                    _status.Text = $"Painted {touched.Length} map(s). Ctrl+Z restores the whole stroke."+(skipped>0?$" Skipped {skipped} incompatible maps.":"");
                }
                catch (Exception e){_status.Text = "Tiles saved; reopen World Overview to refresh previews. " + e.Message;}
                finally{_strokePreview.Clear();View.InvalidateVisual();}
            }
        }
        private void DrawDirectEdits(DrawingContext dc)
        {
            Rect Box(PixelPoint p,int w,int h)=>new(p.X*View.Scale+View.Offset.X,p.Y*View.Scale+View.Offset.Y,w*View.Scale,h*View.Scale);
            foreach(var (at,tile) in _strokePreview)
            {
                var rect=Box(at,1,1);
                if(DirectMode!=2&&_previewGraphics.TryGetValue(tile>=BookMap.KeptBase?tile:BookMap.Keep(_brushLook,tile),out var image))dc.DrawImage(image,rect);
                else dc.FillRectangle(new SolidColorBrush(Color.Parse("#809ad18b")),rect);
            }
            if(_sampling){var a=_sampleStart;var b=_sampleEnd;var r=Box(new(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y)),Math.Abs(a.X-b.X)+1,Math.Abs(a.Y-b.Y)+1);dc.DrawRectangle(null,new Pen(Ui.Gold,2),r);}
            else if(DirectTileMode&&_hover is { } p&&SheetAt(p.X,p.Y)!=null)
            {
                int size=(int)_eraseWidth.Value,w=DirectMode==2?size:DirectMode==3?1:_overviewBrush?.GetLength(1)??1,h=DirectMode==2?size:DirectMode==3?1:_overviewBrush?.GetLength(0)??1;
                if(DirectMode==2)p=new(p.X-size/2,p.Y-size/2);dc.DrawRectangle(null,new Pen(Ui.Gold,1.5),Box(p,w,h));
            }
        }
        private async void OpenWorldContext(Sheet sheet,PixelPoint point)
        {
            if(sheet.Node==null)return;
            View.Select(sheet,false);
            var menu=new ContextMenu();
            MenuItem Item(string title,Action action){var item=new MenuItem{Header=title};item.Click+=(_,_)=>action();return item;}
            menu.Items.Add(Item("Edit this map",()=>Edit(sheet)));
            menu.Items.Add(Item("Pick this tile",()=>{SetWorldMode(3);if(BeginWorldTiles(point,false))FinishWorldTiles();}));
            void Once(int mode){int was=DirectMode;SetWorldMode(mode);if(BeginWorldTiles(point,false))FinishWorldTiles();SetWorldMode(was);}   // (one tile: the next click is the mode's again)
            menu.Items.Add(Item("Draw here",()=>Once(1)));
            menu.Items.Add(Item("Erase here",()=>Once(2)));
            menu.Items.Add(Item("Choose tiles…",()=>BrushPreview=ChooseWorldBrush()));
            menu.Open(View);
            var local=new PixelPoint(point.X-(int)sheet.Box.X,point.Y-(int)sheet.Box.Y);
            try{foreach(var item in await _owner.NeighborInteriorContext(KeyOf(sheet),local))menu.Items.Add(item);}catch(Exception e){_status.Text="Map actions ready; interior links could not be read: "+e.Message;}
        }
    }
}
