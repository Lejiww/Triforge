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
    internal sealed partial class SketchWindow
    {
        internal readonly Dictionary<string,CheckBox> Locks=[];
        private readonly ComboBox _scope=new(){ItemsSource=new[]{"Selected map","Whole world","Painted area"},SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
        private void AddLayers(StackPanel controls)
        {
            controls.Children.Add(new TextBlock{Text="Check to lock. Reroll changes unlocked layers inside the chosen area.",TextWrapping=TextWrapping.Wrap,Foreground=Ui.Muted});
            controls.Children.Add(_scope);
            foreach(string name in new[]{"Landmass","Elevation","Water","Biomes","Vegetation","Roads"})
            {
                var box=Locks[name]=new CheckBox{Content=name,IsChecked=name!="Biomes"};
                var roll=Btn("Reroll",()=>Roll(name));
                roll.IsEnabled=box.IsChecked!=true;
                box.IsCheckedChanged+=(_,_)=>roll.IsEnabled=box.IsChecked!=true;
                controls.Children.Add(new DockPanel{Children={Docked(roll,Dock.Right),box}});
            }
            controls.Children.Add(Btn("Reroll unlocked layers",()=>Roll(null)));
            controls.Children.Add(new TextBlock{Text="Buildings, paths, arrival points and tiles drawn by hand stay.",TextWrapping=TextWrapping.Wrap,Foreground=Ui.Muted});
        }
        internal void Roll(string layer,int? variation=null)
        {
            bool On(string name)=>(layer==null || layer==name) && Locks[name].IsChecked!=true;
            if(!Locks.Keys.Any(On))return;
            int seed=variation??Random.Shared.Next(1,999999);
            double Field(int x,int y,int salt)
            {
                double phase=(seed*salt%9871)/123.0;
                return Math.Sin(x*.11+phase)*.4+Math.Cos(y*.15-phase)*.35+Math.Sin((x+y)*.27+phase*2)*.25;
            }
            var a=Land.Base;
            var sea=new HashSet<PixelPoint>();
            if(On("Water") || On("Landmass"))
            {
                var fringe=new Queue<PixelPoint>();
                foreach(var p in a.Water)if(p.X==0 || p.Y==0 || p.X==a.Width-1 || p.Y==a.Height-1)
                {sea.Add(p);fringe.Enqueue(p);}
                while(fringe.TryDequeue(out var p))
                    foreach(var q in Continent.Adjacent(p))if(a.Water.Contains(q) && sea.Add(q))fringe.Enqueue(q);
            }
            int ceiling=Math.Max(3,a.Geography.MaxTier);
            bool vegetation=On("Vegetation");
            var roads=new HashSet<PixelPoint>();
            for(int n=0;n<Land.World.Maps.Count;n++)
            {
                if(_scope.SelectedIndex==0 && View.Selected!=View.World.Maps[n])continue;
                foreach(var p in a.Cells(n))
                {
                    if(Land.Keep.Contains(p) || Current.Protected.Contains(p) || _scope.SelectedIndex==2 && !Current.Paint.ContainsKey(p))continue;
                    if(!vegetation && Land.Old.GetValueOrDefault(p)?.Terrain is "wild:tree" or "wild:plant")continue;
                    var g=Current.Paint.GetValueOrDefault(p)??new Guide();
                    var original=g;
                    int x=p.X,y=p.Y;
                    bool water=g.Wet<0?a.Water.Contains(p):g.Wet==1;
                    int h=g.Height<0?a.Rise[y,x]:g.Height;
                    if(h==0 && !g.Road)
                    {
                        if(On("Landmass") && (!water || sea.Contains(p)))
                        {
                            double dx=2.0*x/a.Width-1,dy=2.0*y/a.Height-1;
                            water=dx*dx+dy*dy+.42*Field(x,y,11)>.79;
                            g=g with{Wet=water?1:0};
                        }
                        else if(On("Water") && !sea.Contains(p) && x>1 && y>1 && x<a.Width-2 && y<a.Height-2)
                        {
                            water=Field(x,y,13)<-.48;
                            g=g with{Wet=water?1:0};
                        }
                    }
                    if(!water)
                    {
                        if(On("Biomes"))g=g with{Biome=_biomes[Math.Clamp((int)((Field(x,y,7)+1)*.5*_biomes.Length),0,_biomes.Length-1)]};
                        if(On("Elevation") && !g.Road)g=g with{Height=h=Math.Clamp((int)((Field(x,y,17)+.1)*ceiling),0,ceiling),Sheer=false};
                        if(On("Vegetation"))g=g with{Cover=Field(x,y,19)>.15?1:-1};
                        if(On("Roads") && h==0)
                        {
                            roads.Add(p);
                            if(g.Road)g=g with{Road=false};
                        }
                    }
                    if(g!=original)Current.Paint[p]=!vegetation && g.Cover==0 && Land.Live?g with{Cover=-1}:g;
                }
            }
            if(roads.Count>0)
            {
                // A branch always starts on the travel network. Prefer long runs
                // on open ground, without crossing water, cliffs or a protected lot.
                var rng=new Random(seed);
                foreach(var group in roads.GroupBy(p=>a.At(p.X,p.Y)))
                {
                    var allowed=group.ToHashSet();
                    var prev=new Dictionary<PixelPoint,PixelPoint>();
                    var distance=new Dictionary<PixelPoint,int>();
                    var queue=new Queue<PixelPoint>();
                    foreach(var root in allowed.Where(p=>Continent.Adjacent(p).Any(a.Road.Contains)).OrderBy(_=>rng.Next()))
                    {prev[root]=root;distance[root]=0;queue.Enqueue(root);}
                    while(queue.TryDequeue(out var p))
                        foreach(var q in Continent.Adjacent(p))if(allowed.Contains(q) && prev.TryAdd(q,p))
                        {distance[q]=distance[p]+1;queue.Enqueue(q);}
                    if(distance.Count==0)continue;
                    var end=distance.MaxBy(kv=>kv.Value*(.5+rng.NextDouble())).Key;
                    for(;;)
                    {
                        Current.Paint[end]=(Current.Paint.GetValueOrDefault(end)??new Guide()) with{Road=true,Height=0,Wet=0,Cover=-1};
                        if(prev[end]==end)break;
                        end=prev[end];
                    }
                }
            }
            if(vegetation && Land.Live)Current=Current with{Seed=seed};
            Record((layer??"Layers")+" · "+seed);
        }

        private void Display()
        {
            foreach(var m in View.World.Maps)
                m.Image=Compare.IsChecked==true?_original[m.Id]:_rendered.GetValueOrDefault(m.Id,_original[m.Id]);
            foreach(var m in View.World.Maps)
                m.Mask=Compare.IsChecked!=true && _masks.TryGetValue(m.Id,out var mask)?mask:Land.World.Maps.First(x=>x.Id==m.Id).Mask;
            Overlay();
        }
        private void DisposePreview()
        {
            foreach(var m in View.World.Maps)m.Image=_original[m.Id];
            foreach(var bitmap in _rendered.Values)bitmap.Dispose();
            _rendered.Clear();
            foreach(var m in View.World.Maps)m.Mask=Land.World.Maps.First(x=>x.Id==m.Id).Mask;
            foreach(var bitmap in _masks.Values)bitmap.Dispose();
            _masks.Clear();_issues.Clear();_repair.Clear();_issueIndex=0;_jump.IsVisible=_fix.IsVisible=false;
            _canvas?.CanvasMap.Bitmap?.Dispose();_canvas?.Close();_canvas=null;
            _plan=null;_patch=null;Apply.IsEnabled=false;
        }
        internal Exception Failure;
        private int _revision,_shown;
        private bool _closed;
        private Task _worker=Task.CompletedTask;
        private readonly Dictionary<int,Picture> _backgrounds=[];
        internal int Frames {get;private set;}
        private void RefreshTerrain()
        {
            _revision++;
            Failure=null;
            _jump.IsVisible=_fix.IsVisible=false;
            if(Current.Paint.Count==0)DisposePreview();
            UpdateStatus();Overlay();
            if(Current.Paint.Count==0)return;
            _status.Text="Rendering terrain…";
            if(_worker.IsCompleted)_worker=RenderLoop();
            Pending=_worker;
        }

        // One writer. Publish complete intermediate frames while the pointer
        // moves, then drain the latest snapshot before allowing a commit.
        private async Task RenderLoop()
        {
            while(!_closed)
            {
                await Task.Delay(24);
                if(_closed || Current.Paint.Count==0)return;
                int frame=_revision;
                try { await DrawFrame(Current.Copy(),frame); }
                catch(Exception e)
                {
                    if(!_closed && frame==_revision)
                    {
                        Failure=e;DisposePreview();Display();_status.Text=e.Message;
                    }
                }
                if(frame==_revision)return;
            }
        }
        private async Task DrawFrame(Sketch snapshot,int frame)
        {
            var patch=Land.Changed(snapshot);
            if(patch.Count==0)
            {
                DisposePreview();Display();
                _status.Text="No editable tiles here. Include whole tree crowns or release a protected area.";return;
            }
            ShapeWindow canvas=null;
            try
            {
                var a=Land.Base.CopyLand(snapshot.Seed);
                var pins=new HashSet<PixelPoint>(Land.Keep);
                if(Land.Live)
                {
                    for(int n=0;n<Land.World.Maps.Count;n++)
                    foreach(var p in a.Cells(n))if(!patch.Contains(p))pins.Add(p);
                    a.Reserve.UnionWith(pins);a.Bare.UnionWith(pins);
                }
                a.Sculpt(snapshot,pins);
                canvas=new ShapeWindow(Land.Owner,studio:true,continent:a);
                await canvas.DrawContinent(a,Land.Density,_=>{},_canvas);
                if(_closed || Current.Paint.Count==0 || !_drawing && frame!=_revision)return;
                if(Land.Live)
                {
                    foreach(var n in patch.Select(p=>a.At(p.X,p.Y)).Distinct())
                    {
                        var sheet=Land.World.Maps[n];
                        if(!_backgrounds.ContainsKey(sheet.Id))
                            _backgrounds[sheet.Id]=(await Land.Owner.ReadSheet(sheet)).art;
                        if(_closed)return;
                    }
                }
                if(Current.Paint.Count==0 || !_drawing && frame!=_revision)return;
                DisposePreview();
                _patch=patch;
                _canvas=canvas;
                for(int n=0;n<Land.World.Maps.Count;n++)
                {
                    var m=Land.World.Maps[n];
                    if(Land.Live && !a.Cells(n).Any(patch.Contains))continue;
                    var (pic,mask)=canvas.PreviewRegion(a,new Sheet(n,m.Title,0,0,a.Wide(n),a.Tall(n)));
                    if(Land.Live)
                    {
                        var before=_backgrounds[m.Id];
                        foreach(var p in a.Cells(n))
                        {
                            if(patch.Contains(p))continue;
                            var q=a.Local(n,p);
                            for(int j=0;j<16;j++)
                            {
                                int offset=((q.Y*16+j)*pic.Width+q.X*16)*4;
                                Array.Copy(before.Bgra,offset,pic.Bgra,offset,64);
                            }
                        }
                    }
                    Validate(n,mask,a);
                    _rendered[m.Id]=Bitmaps.From(pic);
                }
                _jump.Content=$"View issues ({_issues.Count})";
                _jump.IsVisible=_fix.IsVisible=_issues.Count>0;
                _plan=a;_shown=frame;Frames++;Display();
                Apply.IsEnabled=!_drawing && frame==_revision;
                if(frame==_revision)
                    _status.Text=$"{patch.Count:N0} editable tiles across {patch.Select(p=>a.At(p.X,p.Y)).Distinct().Count()} maps  ·  Live preview  ·  Nothing applied yet";
            }
            finally
            {
                if(canvas!=null && canvas!=_canvas){canvas.CanvasMap.Bitmap?.Dispose();canvas.Close();}
            }
        }
        internal async Task Save()
        {
            if(_busy || _drawing || !Apply.IsEnabled)return;
            _busy=true;((Control)Content).IsEnabled=false;
            try
            {
                if(Land.Live)
                {
                    await Land.Owner.CommitSketch(Land,_plan,_canvas,_patch,Current.Protected);
                }
                Accepted=true;
            }
            catch(Exception e){Failure=e;_status.Text=e.Message;}
            finally{_busy=false;((Control)Content).IsEnabled=true;}
            if(Accepted)Close();
        }
    }
}
