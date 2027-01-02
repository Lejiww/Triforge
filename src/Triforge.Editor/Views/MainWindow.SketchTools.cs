using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal SketchWindow SketchDialog;
    internal sealed partial class OverviewPanel
    {
        internal Continent Draft;
        internal Sketch Prior;
        internal int Density=58;
        internal Action<Sketch> Accept;
        internal readonly Button PaintWorld=new(){Content="Paint world"};
        internal async Task OpenSketch()
        {
            if (_owner.VanillaOnly) { _status.Text = "Drawing biomes needs mixed tiles: set Allowed to All tiles on the Map page. Tiles can be drawn here in any case."; return; }
            if(_owner.SketchDialog!=null || View.World==null)return;
            if(_owner.Shapes!=null || _owner._worldBroken || _owner._bookBroken || _owner._painting || _owner._committingPaint)
            {_status.Text="Finish the current edit and check the project data first.";return;}
            if(View.World.Maps.Any(m=>m.Image==null)){_status.Text="Wait for every map to finish loading.";return;}
            try
            {
                var landscape=new Landscape(_owner,View.World,Draft,Density);
                var lab=_owner.SketchDialog=new SketchWindow(landscape,Prior,View.Selected);
                _owner.FitGenerator(lab);
                await lab.ShowDialog((Window)TopLevel.GetTopLevel(this));
                if(lab.Accepted)
                {
                    if(Draft!=null)Accept(lab.Current);
                    else Start();
                }
            }
            catch(Exception e){_status.Text=e.Message;}
            finally{_owner.SketchDialog=null;}
        }
    }

    internal sealed partial class SketchWindow:Window
    {
        internal readonly Landscape Land;
        internal readonly Mosaic View=new(){Edges=true};
        internal readonly ComboBox Tool=new(){HorizontalAlignment=HorizontalAlignment.Stretch};
        internal readonly ComboBox Climate=new(){HorizontalAlignment=HorizontalAlignment.Stretch};
        internal readonly Slider Size=new(){Minimum=1,Maximum=45,TickFrequency=2,IsSnapToTickEnabled=true,Value=9};
        internal readonly ComboBox Channel=new(){ItemsSource=new[]{"Widen downstream","Even channel","Split delta"},SelectedIndex=0};
        private int _length;
        private bool _first;
        private readonly Dictionary<PixelPoint,Guide> _mouth=[];
        internal readonly ComboBox Tier=new(){ItemsSource=Enumerable.Range(0,MaxHill+1).Select(n=>n==0?"Flat":$"Tier {n}").ToArray(),SelectedIndex=1};
        internal readonly CheckBox Sheer=new(){Content="Sheer sides"};
        private readonly ComboBox _ridgeHeight=new(){ItemsSource=Enumerable.Range(1,MaxHill).Select(n=>$"Ridge height · {n}").ToArray(),SelectedIndex=2};
        internal readonly Button Apply=new(){Classes={"accent"},Foreground=Ui.GoldInk};

        internal readonly CheckBox Compare=new(){Content="Show original"};
        internal readonly CheckBox Limit=new(){Content="Selected map only"};
        internal readonly CheckBox Guards=new(){Content="Show protected tiles",IsChecked=true};
        private readonly TextBlock _status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(10)};
        private readonly TextBlock _tip=new(){TextWrapping=TextWrapping.Wrap,Foreground=Ui.Muted};
        private readonly ComboBox _lens=new(){ItemsSource=new[]{"Artwork","Elevation","Biomes"},SelectedIndex=0,Width=125};
        private readonly ComboBox _history=new(){HorizontalAlignment=HorizontalAlignment.Stretch};
        private readonly List<(string Name,Sketch Data)> _versions=[];
        private readonly Dictionary<int,WriteableBitmap> _original=[];
        private readonly Dictionary<int,WriteableBitmap> _rendered=[];
        private readonly int[] _biomes;
        internal readonly ComboBox Collection;
        private readonly Button _undo=new(){Content="Undo"},_redo=new(){Content="Redo"};
        private readonly List<Bitmap> _thumbnails=[];
        private int _at;
        private bool _selecting,_drawing,_erase,_busy;
        private PixelPoint _last;
        private ShapeWindow _canvas;
        private Continent _plan;
        private HashSet<PixelPoint> _patch;
        private WriteableBitmap _overlay;
        internal Sketch Current;
        internal bool Accepted;
        private bool _throwAway,_asking;
        private int _kept;   // (the version kept in a file, or the one it began with)
        private async Task AskClose()
        {
            if(_asking)return;
            _asking=true;
            try{if(await Dialogs.Ask(this,"Throw this sketch away?","What you have painted is not in the world yet. Save draft keeps it for later.","Throw it away","Keep painting")!=0)return;}
            finally{_asking=false;}
            _throwAway=true;Close();
        }
        internal Task Pending=Task.CompletedTask;
        internal Ink Brush=>(Ink)Tool.SelectedIndex;
        private static Button Btn(string name,Action action)
        {
            var b=new Button{Content=name};b.Click+=(_,_)=>action();return b;
        }
        private static TextBlock Head(string title)=>new(){Text=title,Foreground=Ui.Gold,FontWeight=FontWeight.Bold};
        internal SketchWindow(Landscape land,Sketch prior,Sheet selected)
        {
            Land=land;
            Title="GD Editor  ·  World Overview  /  Draw the world";
            Width=1280;Height=820;MinWidth=900;MinHeight=580;
            ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;
            Current=prior?.Copy()??new(new(),new(land.Guards),land.Base.Seed);
            var sheets=new List<Sheet>();
            foreach(var m in land.World.Maps)
            {
                _original[m.Id]=m.Image;
                var copy=new Sheet(m.Id,m.Title,(int)m.Box.X,(int)m.Box.Y,(int)m.Box.Width,(int)m.Box.Height){Image=m.Image,Mask=m.Mask};
                copy.Links.UnionWith(m.Links);copy.Doors.AddRange(m.Doors);sheets.Add(copy);
            }
            View.World=new(land.World.Name,sheets);
            View.Selected=sheets.First(m=>m.Id==selected.Id);
            View.Changed=UpdateStatus;View.Activate=m=>View.Select(m,true);
            View.BeginStroke=BeginStroke;View.DragStroke=Drag;View.EndStroke=Finish;
            View.DrawGuide=dc=>{
                if(_overlay!=null && !Compare.IsChecked.GetValueOrDefault())
                    dc.DrawImage(_overlay,new Rect(View.Offset.X,View.Offset.Y,land.Base.Width*View.Scale,land.Base.Height*View.Scale));
            };
            Tool.ItemsSource=new[]{"Pan & select","Protect","Unprotect","Erase draft","Biome","Height","Lake","Dry land","Road","Clearing","Forest","River","Mountain ridge","Valley"};
            _biomes=land.Base.Dark?[10,11,12,13,14,15]:[9,8,2,3,4,5,6,7];
            Climate.ItemsSource=_biomes.Select(i=>Continent.Biome(i,land.Base.Geography.ClassicDark)).ToArray();Climate.SelectedIndex=1;
            Tool.SelectionChanged+=(_,_)=>{
                Climate.IsVisible=Brush==Ink.Biome;Tier.IsVisible=Brush==Ink.Height;Channel.IsVisible=Brush==Ink.River;
                _ridgeHeight.IsVisible=Brush==Ink.Ridge;
                Sheer.IsVisible=Brush is Ink.Height or Ink.Ridge;
                _tip.Text=Brush switch {
                    Ink.Pan=>"Drag to pan. Click a region to select it.",
                    Ink.Protect=>land.Live?"Apply and save the project to keep protection. Use Unprotect to release it.":"Protect this terrain in the plan. Save a draft to keep the mask.",
                    Ink.Release=>"Takes your drawing away. Entrances, tiles drawn by hand and buildings stay.",
                    Ink.Height or Ink.Ridge=>"Use a broad stroke for terraces. Sheer sides keeps the height to the edge. Ramps open where both lanes fit.",
                    Ink.River=>"Drag from spring to mouth. Width sets the broadest part. Split delta forks at the end of your stroke.",
                    Ink.Forest=>"Draw forest ground with more trees. Leave room for whole treetops.",
                    Ink.Road=>"Trace a path on dry land. Existing region transfers stay in place.",
                    _=>"Drag across maps. Right-drag restores the original. Middle-drag pans."};
            };
            Tool.SelectedIndex=(int)Ink.Biome;
            var diameter=Head("");
            void WidthText()=>diameter.Text=$"Brush width  ·  {(int)Size.Value} tiles";
            Size.ValueChanged+=(_,_)=>WidthText();WidthText();
            _undo.Click+=(_,_)=>Recall(_at-1);_redo.Click+=(_,_)=>Recall(_at+1);
            _history.SelectionChanged+=(_,_)=>{if(!_selecting)Recall(_history.SelectedIndex);};
            Compare.IsCheckedChanged+=(_,_)=>Display();
            Guards.IsCheckedChanged+=(_,_)=>Overlay();
            Apply.Content=land.Live?"Apply to world":"Use in world plan";
            Apply.Click+=(_,_)=>Pending=Save();

            var cancel=Btn("Cancel",Close);cancel.IsCancel=true;
            var bar=new WrapPanel{Margin=new Thickness(8),ItemSpacing=6,LineSpacing=5,Children={
                Btn("−",()=>View.Zoom(.8)),Btn("+",()=>View.Zoom(1.25)),Btn("Fit World",View.Fit),
                _undo,_redo,Compare,Guards}};
            var border=new CheckBox{Content="Boundaries",IsChecked=true};
            border.IsCheckedChanged+=(_,_)=>{View.Edges=border.IsChecked==true;View.InvalidateVisual();};
            bar.Children.Add(border);AddChecks(bar);
            bar.Children.Add(_lens);_lens.SelectionChanged+=(_,_)=>Overlay();
            var controls=new StackPanel{Spacing=7,Margin=new Thickness(12),Children={
                Head("Paint world"),Tool,Climate,Tier,_ridgeHeight,Sheer,Channel,diameter,Size,Limit,_tip,Head("Generation layers")}};
            if(land.Live && land.Base.Dark)
            {
                var collection=Collection=new ComboBox{ItemsSource=new[]{"Classic - original game","Extended - custom biomes"},
                    SelectedIndex=land.Base.Geography.ClassicDark?0:1,HorizontalAlignment=HorizontalAlignment.Stretch};
                controls.Children.Insert(1,collection);
                ToolTip.SetTip(collection,"Applies to the current draft. Untouched tiles keep their saved artwork.");
                collection.SelectionChanged+=(_,_)=>{
                    int selected=Climate.SelectedIndex;
                    land.Base.Geography=land.Base.Geography with{ClassicDark=collection.SelectedIndex==0};
                    Climate.ItemsSource=_biomes.Select(i=>Continent.Biome(i,land.Base.Geography.ClassicDark)).ToArray();
                    Climate.SelectedIndex=selected;
                    RefreshTerrain();
                };
            }
            AddLayers(controls);
            controls.Children.Insert(0,_history);
            controls.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,Spacing=5,Children={
                Btn("Save draft",()=>Pending=DraftFile(true)),Btn("Load draft",()=>Pending=DraftFile(false))}});
            _history.MaxDropDownHeight=360;
            var actions=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,Margin=new Thickness(10),Children={cancel,Apply}};
            var inspector=new DockPanel{Width=292,Background=Ui.Island,Children={
                Docked(actions,Dock.Bottom),new ScrollViewer{Content=controls,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}}};
            Content=new DockPanel{Children={Docked(bar,Dock.Top),Docked(_status,Dock.Bottom),Docked(inspector,Dock.Left),View}};
            Closing+=(_,e)=>{
                if(_busy){e.Cancel=true;return;}
                if(Accepted || SelfTesting || _throwAway || _at==_kept)return;
                e.Cancel=true;_=AskClose();
            };
            Closed+=(_,_)=>{_closed=true;DisposePreview();_overlay?.Dispose();foreach(var image in _thumbnails)image.Dispose();};
            Record("Original");
        }

        internal bool BeginStroke(PixelPoint p,bool erase)
        {
            if(Brush==Ink.Pan || _busy || Compare.IsChecked==true)return false;
            if(Limit.IsChecked!=true && _scope.SelectedIndex==0)
            {
                int n=Land.Base.At(p.X,p.Y);
                if(n>=0)View.Select(View.World.Maps[n],false);
            }
            _drawing=true;_erase=erase;_last=p;_length=0;_first=true;_mouth.Clear();
            Drag(p);return true;
        }
        internal void Drag(PixelPoint p)
        {
            if(!_drawing || !_first && p==_last)return;
            bool river=Brush==Ink.River && !_erase;
            // Move the temporary fork with the tip, restoring anything it
            // covered, including earlier strokes and the main channel.
            foreach(var (cell,prior) in _mouth)
                if(prior==null)Current.Paint.Remove(cell);else Current.Paint[cell]=prior;
            _mouth.Clear();
            int steps=Math.Max(1,Math.Max(Math.Abs(p.X-_last.X),Math.Abs(p.Y-_last.Y)));
            int maximum=(int)Size.Value/2;
            bool Allowed(PixelPoint q)=>Land.Base.At(q.X,q.Y)>=0 && (Limit.IsChecked!=true || View.Selected.Box.Contains(new Point(q.X+.5,q.Y+.5)));
            int radius=maximum;
            for(int k=1;k<=steps;k++)
            {
                int x=_last.X+(p.X-_last.X)*k/steps,y=_last.Y+(p.Y-_last.Y)*k/steps;
                if(!_first)_length++;
                _first=false;
                if(river && Channel.SelectedIndex!=1)radius=Math.Min(maximum,1+_length/5);
                for(int j=-radius;j<=radius;j++)for(int i=-radius;i<=radius;i++)
                {
                    if(i*i+j*j>radius*radius)continue;
                    var q=new PixelPoint(x+i,y+j);
                    if(!Allowed(q))continue;
                    if(Brush==Ink.Release || _erase && Brush==Ink.Protect){Current.Protected.Remove(q);continue;}
                    if(Land.Keep.Contains(q) || Current.Protected.Contains(q))continue;
                    if(Brush==Ink.Protect){Current.Protected.Add(q);continue;}
                    if(_erase || Brush==Ink.Restore){Current.Paint.Remove(q);continue;}
                    var g=Current.Paint.GetValueOrDefault(q)??new Guide();
                    Current.Paint[q]=Brush switch {
                        Ink.Biome=>g with{Biome=_biomes[Climate.SelectedIndex]},
                        Ink.Height=>g with{Height=Tier.SelectedIndex,Wet=0,Road=false,Sheer=Sheer.IsChecked==true},
                        Ink.Water or Ink.River=>g with{Wet=1,Height=0,Road=false},
                        Ink.Land or Ink.Valley=>g with{Wet=0,Height=0,Road=false},
                        Ink.Road=>g with{Wet=0,Height=0,Road=true,Cover=-1},
                        Ink.Clearing=>g with{Cover=-1},
                        Ink.Forest=>g with{Wet=0,Cover=1,Biome=Land.Base.Dark?10:8},
                        Ink.Ridge=>g with{Wet=0,Height=_ridgeHeight.SelectedIndex+1,Road=false,Sheer=Sheer.IsChecked==true},
                        _=>g};
                }
            }
            if(river && Channel.SelectedIndex==2 && _length>=4)
            {
                double dx=(p.X-_last.X)/(double)steps,dy=(p.Y-_last.Y)/(double)steps;
                int r=radius/2;
                foreach(int side in new[]{-1,1})
                for(int t=1;t<=4*(radius+2);t++)
                {
                    int x=p.X+(int)Math.Round((dx-side*dy*.8)*t/2);
                    int y=p.Y+(int)Math.Round((dy+side*dx*.8)*t/2);
                    for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)
                    {
                        var q=new PixelPoint(x+i,y+j);
                        if(i*i+j*j>r*r || !Allowed(q) || Land.Keep.Contains(q) || Current.Protected.Contains(q))continue;
                        var prior=Current.Paint.GetValueOrDefault(q);
                        _mouth.TryAdd(q,prior);
                        Current.Paint[q]=(prior??new Guide()) with{Wet=1,Height=0,Road=false};
                    }
                }
            }
            _last=p;RefreshTerrain();
        }
        internal void Finish()
        {
            if(!_drawing)return;
            _drawing=false;_mouth.Clear();Record(Tool.SelectedItem?.ToString()??"Stroke",true);
        }
        private void Record(string label,bool stroke=false)
        {
            if(_at+1<_versions.Count)_versions.RemoveRange(_at+1,_versions.Count-_at-1);
            _versions.Add((label,Current.Copy()));
            while(_thumbnails.Count>=_versions.Count){_thumbnails[^1].Dispose();_thumbnails.RemoveAt(_thumbnails.Count-1);}
            var miniature=new Picture(64,42);
            for(int y=0;y<42;y++)for(int x=0;x<64;x++)
            {
                var p=new PixelPoint(x*Land.Base.Width/64,y*Land.Base.Height/42);
                var g=Current.Paint.GetValueOrDefault(p);
                int color=Current.Protected.Contains(p)?0x38e1e1:g?.Road==true?0xffcc55:
                    (g?.Wet==1 || (g==null || g.Wet<0) && Land.Base.Water.Contains(p))?0x3063a1:
                    g?.Height>0?0xf6dbbd:g!=null?0x92ca5c:0x416543;
                int k=(y*64+x)*4;
                miniature.Bgra[k]=(byte)color;miniature.Bgra[k+1]=(byte)(color>>8);miniature.Bgra[k+2]=(byte)(color>>16);miniature.Bgra[k+3]=255;
            }
            _thumbnails.Add(Bitmaps.From(miniature));
            while(_versions.Count>32 || _versions.Count>2 && _versions.Sum(v=>(long)v.Data.Paint.Count+v.Data.Protected.Count)>1600000){_versions.RemoveAt(0);_thumbnails[0].Dispose();_thumbnails.RemoveAt(0);}
            _selecting=true;
            _history.ItemsSource=Enumerable.Range(0,_versions.Count).ToArray();
            _history.ItemTemplate=new Avalonia.Controls.Templates.FuncDataTemplate<int>((i,_)=>
                i<0 || i>=_versions.Count?new TextBlock():new StackPanel{Orientation=Orientation.Horizontal,Spacing=7,Children={
                    new Image{Source=_thumbnails[i],Width=42,Height=28},
                    new TextBlock{Text=$"{i+1} · {_versions[i].Name}",VerticalAlignment=VerticalAlignment.Center}}});
            _selecting=false;Recall(_versions.Count-1,stroke);
        }
        internal void Recall(int index,bool stroke=false)
        {
            if(index<0 || index>=_versions.Count || _busy)return;
            _at=index;Current=_versions[index].Data.Copy();
            _selecting=true;_history.SelectedIndex=index;_selecting=false;
            _undo.IsEnabled=index>0;_redo.IsEnabled=index+1<_versions.Count;
            Compare.IsChecked=false;
            if(stroke)UpdateStatus();else RefreshTerrain();
        }
        private void UpdateStatus()
        {
            _status.Text=$"{View.Selected.Title}   ·   {Current.Paint.Count:N0} painted   ·   {Current.Protected.Count:N0} protected   ·   Scroll to zoom, middle-drag to pan";

            Apply.IsEnabled=!_drawing && (_shown==_revision && _canvas!=null || Land.Live && Current.Paint.Count==0);
        }
        private void Overlay()
        {
            var pic=new Picture(Land.Base.Width,Land.Base.Height);
            void Dot(PixelPoint p,int rgb,byte opacity)
            {
                if((uint)p.X>=pic.Width || (uint)p.Y>=pic.Height)return;
                int i=(p.Y*pic.Width+p.X)*4;
                pic.Bgra[i]=(byte)rgb;pic.Bgra[i+1]=(byte)(rgb>>8);pic.Bgra[i+2]=(byte)(rgb>>16);pic.Bgra[i+3]=opacity;
            }
            int Color(int id)=>id switch {
                2=>0x978783,3=>0x98ac72,4=>0x457e73,5=>0x5c9980,6=>0xc99758,7=>0xe4c080,8=>0x306340,
                10=>0x475342,11=>0x746073,12=>0x326267,13=>0x935f58,14=>0x694783,15=>0xbf4828,_=>0x79a557};
            if(_lens.SelectedIndex>0)
            {
                var a=_plan??Land.Base;
                for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)
                {
                    var p=new PixelPoint(x,y);
                    Dot(p,a.Water.Contains(p)?0x296499:_lens.SelectedIndex==2?Color(a.Soil[y,x]):
                        ElevationColor(a.Rise[y,x]),192);
                }
            }
            if(Failure!=null && Compare.IsChecked!=true)foreach(var (p,g) in Current.Paint)
                Dot(p,g.Road?0xffbe4d:g.Wet==1?0x2596ff:g.Height>0?ElevationColor(g.Height):g.Cover<0?0xb2cc6b:
                    Color(g.Biome),178);
            if(Guards.IsChecked==true)
            {
                foreach(var p in Land.Keep)Dot(p,0x6f658c,85);
                foreach(var p in Current.Protected)Dot(p,0x30def3,185);
            }
            foreach(var issue in _issues)Dot(issue.Cell,0xff3838,255);
            if(_overlay==null)_overlay=Bitmaps.From(pic);
            else Bitmaps.Update(_overlay,pic,new PixelRect(0,0,pic.Width,pic.Height));
            View.InvalidateVisual();
        }
    }
}
