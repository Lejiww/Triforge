using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly Dictionary<(int Map,int Layer),int[,]> _extraLayerWork=new();
    private int _activeExtraLayer;
    private ComboBox _numberedLayerPicker;
    private Button _numberedLayerOptions;
    private bool _updatingLayerPicker;
    private int[] _numberedLayerChoices=Array.Empty<int>();
    private Picture _extraComposite;
    private WriteableBitmap _extraCompositeBitmap;
    private bool ExtraLayerAllowed=>_open?.Kind==MapKind.Field||(_open?.Kind==MapKind.Area&&_open.Id<0x80);
    private bool ExtraLayerPainting=>ExtraLayerAllowed&&UpperPainting&&_activeExtraLayer>=3&&ExtraDefinition(_activeExtraLayer)!=null;
    private BookLayerDefinition ExtraDefinition(int id)=>_project.LayerDefinitions().FirstOrDefault(d=>d.Id==id);
    private string AuthoredUpperPart=>ExtraLayerPainting?$"extra:{OpenKey}:{_activeExtraLayer}":$"upper:{OpenKey}";
    private int[,] ActiveUpper=>ExtraLayerPainting?ExtraLayerOf(OpenKey,_activeExtraLayer):UpperOf(OpenKey);

    private List<BookLayerTiles> LayerStack(int map,bool create=false)
    {
        if(IsFieldKey(map))
        {
            var m=_project.Map(map-FieldBase);
            if(m==null)return null;
            if(create)m.Layers??=new();
            return m.Layers;
        }
        var a=_project.AreaLayerStack(map);
        if(a==null&&create)
        {
            a=new(){Area=map,Size=UpperOf(map).GetLength(1)};
            (_project.AreaLayers??=new()).Add(a);
        }
        return a?.Layers;
    }

    private int[,] ExtraLayerOf(int map,int layer)
    {
        var ground=_work.TryGetValue(map,out var t)?t:LoadTiles(map);
        int h=ground.GetLength(0),w=ground.GetLength(1);
        var key=(map,layer);
        if(_extraLayerWork.TryGetValue(key,out var old)&&old.GetLength(0)==h&&old.GetLength(1)==w)return old;
        var grid=new int[h,w];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)grid[y,x]=-1;
        var saved=LayerStack(map)?.FirstOrDefault(l=>l.Id==layer);
        if(old==null&&saved!=null&&saved.Width is >0 and <=256&&saved.Height is >0 and <=256)
        {
            var flat=BookUpper.Decode(saved.Tiles,saved.Width*saved.Height);
            for(int y=0;y<Math.Min(h,saved.Height);y++)for(int x=0;x<Math.Min(w,saved.Width);x++)grid[y,x]=flat[y*saved.Width+x];
        }
        else if(old!=null)
            for(int y=0;y<Math.Min(h,old.GetLength(0));y++)for(int x=0;x<Math.Min(w,old.GetLength(1));x++)grid[y,x]=old[y,x];
        return _extraLayerWork[key]=grid;
    }

    private void SyncExtraLayers()
    {
        foreach(var m in _project.Maps)if(m.Layers!=null)foreach(var l in m.Layers.ToArray())if(l.Width!=m.Width||l.Height!=m.Height)ExtraLayerOf(FieldBase+m.Id,l.Id);
        foreach(var key in _extraLayerWork.Keys.ToArray())
        {
            if((IsFieldKey(key.Map)&&_project.Map(key.Map-FieldBase)==null)||ExtraDefinition(key.Layer)==null)
            {_extraLayerWork.Remove(key);continue;}
            var grid=ExtraLayerOf(key.Map,key.Layer);
            var code=BookUpper.Encode(grid.Cast<int>().ToArray());
            var old=LayerStack(key.Map);
            if(code==null){old?.RemoveAll(l=>l.Id==key.Layer);continue;}
            _project.NumberedLayers??=WorldBook.DefaultLayers();
            var stack=LayerStack(key.Map,true);
            stack.RemoveAll(l=>l.Id==key.Layer);
            stack.Add(new(){Id=key.Layer,Width=grid.GetLength(1),Height=grid.GetLength(0),Tiles=code});
        }
        foreach(var m in _project.Maps)if(m.Layers is {Count:0})m.Layers=null;
        _project.AreaLayers?.RemoveAll(a=>a.Layers.Count==0);
        if(_project.AreaLayers is {Count:0})_project.AreaLayers=null;
    }
    private void ResetExtraLayerWork()
    {
        _extraLayerWork.Clear();_extraComposite=null;_extraCompositeBitmap=null;
        if(ExtraDefinition(_activeExtraLayer)==null)_activeExtraLayer=0;
    }
    private static (int Map,int Layer) DecodeExtraPart(string part)
    {
        var p=part.Split(':');return(int.Parse(p[1]),int.Parse(p[2]));
    }
    private void PutExtraLayer(int key,int layer,int[,] tiles)
    {
        _extraLayerWork[(key,layer)]=(int[,])tiles.Clone();
        if(OpenPaints&&OpenKey==key)ShowUpperView();
    }

    private IEnumerable<(BookLayerDefinition Definition,int[,] Tiles)> VisibleExtraLayers(int key)
    {
        var stored=LayerStack(key);
        foreach(var d in _project.LayerDefinitions().Where(d=>d.Visible).OrderBy(d=>d.Id))
            if(_extraLayerWork.ContainsKey((key,d.Id))||stored?.Any(l=>l.Id==d.Id)==true)
                yield return(d,ExtraLayerOf(key,d.Id));
    }
    private IEnumerable<int> ExtraTilesForView(int key)=>VisibleExtraLayers(key).SelectMany(l=>l.Tiles.Cast<int>());

    // The reserved Upper image is left untouched for terrain, animated banks, and collision.
    // Composite the independent overlays onto a separate editor bitmap.
    private void RebuildExtraView()
    {
        if(!OpenPaints||_upperPic==null)return;
        var all=VisibleExtraLayers(OpenKey).Where(l=>l.Tiles.Cast<int>().Any(t=>t>=0)).ToArray();
        if(all.Length==0)
        {_extraComposite=null;_extraCompositeBitmap=null;_map.Upper=_upperBmp;return;}
        _extraComposite=new Picture(_upperPic.Width,_upperPic.Height);
        Array.Copy(_upperPic.Bgra,_extraComposite.Bgra,_upperPic.Bgra.Length);
        foreach(var (d,tiles) in all)
            for(int y=0;y<tiles.GetLength(0);y++)for(int x=0;x<tiles.GetLength(1);x++)
                if(tiles[y,x]>=0&&UpperPixels(tiles[y,x]) is {} px)BlendExtraTile(_extraComposite,x,y,px);
        _extraCompositeBitmap=Bitmaps.From(_extraComposite);
        _map.Upper=_extraCompositeBitmap;
    }
    private static void BlendExtraTile(Picture picture,int x,int y,uint[] pixels)
    {
        if(pixels==null||pixels.Length<256)return;
        for(int j=0;j<256;j++)
        {
            uint src=pixels[j];int a=(int)(src>>24);
            if(a==0)continue;
            int at=((y*16+j/16)*picture.Width+x*16+j%16)*4, old=picture.Bgra[at+3];
            int total=a+(old*(255-a)+127)/255;
            for(int k=0;k<3;k++)
            {
                int c=(int)(src>>(16-k*8)&255);
                picture.Bgra[at+k]=(byte)((c*a+picture.Bgra[at+k]*old*(255-a)/255+total/2)/Math.Max(1,total));
            }
            picture.Bgra[at+3]=(byte)total;
        }
    }
    private void RefreshExtraCells(IEnumerable<PixelPoint> cells)
    {
        if(_extraComposite==null||_extraCompositeBitmap==null){RebuildExtraView();return;}
        var layers=VisibleExtraLayers(OpenKey).ToArray();
        foreach(var p in cells.Distinct())
        {
            if(p.X<0||p.Y<0||p.X*16+16>_upperPic.Width||p.Y*16+16>_upperPic.Height)continue;
            for(int y=0;y<16;y++)
            {
                int at=((p.Y*16+y)*_upperPic.Width+p.X*16)*4;
                Array.Copy(_upperPic.Bgra,at,_extraComposite.Bgra,at,64);
            }
            foreach(var (_,grid) in layers)if(UpperPixels(grid[p.Y,p.X]) is {} px)BlendExtraTile(_extraComposite,p.X,p.Y,px);
            Bitmaps.Update(_extraCompositeBitmap,_extraComposite,new PixelRect(p.X*16,p.Y*16,16,16));
        }
        _map.InvalidateVisual();
    }
    private void ApplyAuthoredUpper(IEnumerable<(int X,int Y,int Tile)> changes)
    {
        if(!ExtraLayerPainting){ApplyUpper(changes);return;}
        var def=ExtraDefinition(_activeExtraLayer);
        if(def.Locked||!def.Visible){_state.Text=$"Layer {def.Id} is hidden or locked.";return;}
        var grid=ActiveUpper;var changed=new List<PixelPoint>();bool missing=false;
        foreach(var (x,y,t) in changes)
        {
            if((uint)x>=grid.GetLength(1)||(uint)y>=grid.GetLength(0)||grid[y,x]==t)continue;
            grid[y,x]=t;changed.Add(new(x,y));missing|=t>=0&&UpperPixels(t)==null;
        }
        if(missing||_upperPic==null)ShowUpperView();else RefreshExtraCells(changed);
        ShowSolidMarks();
    }

    private Control NumberedLayerPicker()
    {
        var picker=_numberedLayerPicker=new ComboBox{Name="NumberedMapLayer",Width=148,MinHeight=32,MaxDropDownHeight=430};
        ToolTip.SetTip(picker,"Numbered map layers. F5/F6 still select ground/upper; keys 1–9 select numbered layers.");
        picker.SelectionChanged+=(_,_)=>{if(!_updatingLayerPicker&&picker.SelectedIndex>=0&&picker.SelectedIndex<_numberedLayerChoices.Length)ChooseNumberedLayer(_numberedLayerChoices[picker.SelectedIndex]);};
        return picker;
    }
    private Control NumberedLayerOptions()
    {
        var b=_numberedLayerOptions=new Button{Name="ManageMapLayers",Content="Layers…",Classes={"flat"},MinHeight=32};
        ToolTip.SetTip(b,"Create, name, show, lock and set collision/actor ordering of your map layers.");
        b.Click+=(_,_)=>_ = EditNumberedLayers();return b;
    }
    private void ShowNumberedLayerPicker()
    {
        if(_numberedLayerPicker==null)return;
        bool area=OpenPaints&&_open!=null,room=InRoomObjects;
        _numberedLayerPicker.IsVisible=!EventsOn&&(area||room);
        _numberedLayerOptions.IsVisible=!EventsOn&&area&&ExtraLayerAllowed;
        if(!_numberedLayerPicker.IsVisible)return;
        var list=room?new List<(int Id,string Name)>{(1,"1 • Floor & walls"),(2,"2 • Below"),(3,"3 • On top")}:
            new List<(int,string)>{(1,"1 • Ground"),(2,"2 • Above Link")};
        if(area&&ExtraLayerAllowed)list.AddRange(_project.LayerDefinitions().OrderBy(d=>d.Id).Select(d=>(d.Id,$"{d.Id} • {d.Name}"+(d.Locked?" 🔒":"")+(!d.Visible?" (hidden)":""))));
        _updatingLayerPicker=true;
        try
        {
            _numberedLayerChoices=list.Select(l=>l.Item1).ToArray();
            _numberedLayerPicker.ItemsSource=list.Select(l=>l.Item2).ToArray();
            int selected=room?(_layer==EditLayer.Upper?3:_roomLowerLayer+1):_layer==EditLayer.Upper?(_activeExtraLayer>=3?_activeExtraLayer:2):1;
            _numberedLayerPicker.SelectedIndex=EventsOn?-1:Array.IndexOf(_numberedLayerChoices,selected);
        }
        finally{_updatingLayerPicker=false;}
    }
    private void ChooseNumberedLayer(int id)
    {
        if(InRoomObjects)
        {if(id==3)SetLayer(EditLayer.Upper);else if(id is 1 or 2){SetRoomLowerLayer(id-1);SetLayer(EditLayer.Lower);}return;}
        if(!OpenPaints)return;
        if(id==1)SetLayer(EditLayer.Lower);
        else if(id==2)SetLayer(EditLayer.Upper);
        else if(ExtraLayerAllowed&&ExtraDefinition(id)!=null)SetLayer(EditLayer.Upper,id);
    }
    private async Task EditNumberedLayers()
    {
        if(!OpenPaints||_painting)return;
        var drafts=_project.LayerDefinitions().Select(d=>d with{}).ToList();
        var window=new EventWindow("Numbered map layers","Ground (1) and Above Link (2) are always there. The layers from 3 on are your own: name them, hide them, and choose whether they stop Link (on your own maps).",w=>
        {
            var rows=new StackPanel{Spacing=8,Margin=new Thickness(12,4,12,4)};
            foreach(var d in drafts.OrderBy(d=>d.Id).ToArray())
            {
                int i=drafts.FindIndex(a=>a.Id==d.Id);
                var title=new TextBlock{Text=$"Layer {d.Id}",Foreground=Ui.Gold,FontWeight=FontWeight.Bold};
                var name=w.Text(d.Name,v=>drafts[i]=drafts[i] with{Name=v});
                var flags=new WrapPanel{Children={
                    w.Check("Above actors",d.AboveActors,v=>drafts[i]=drafts[i] with{AboveActors=v}),
                    w.Check("Stops Link (your own maps)",d.Solid,v=>drafts[i]=drafts[i] with{Solid=v}),
                    w.Check("Show in editor",d.Visible,v=>drafts[i]=drafts[i] with{Visible=v}),
                    w.Check("Lock painting",d.Locked,v=>drafts[i]=drafts[i] with{Locked=v})
                }};
                rows.Children.Add(new Border{Background=Ui.Bg,CornerRadius=new CornerRadius(8),Padding=new Thickness(8),Child=new StackPanel{Spacing=5,Children={title,name,flags}}});
            }
            var add=EventWindow.Action("Add numbered layer",()=>{int id=drafts.Select(d=>d.Id).DefaultIfEmpty(2).Max()+1;if(id<=32){drafts.Add(new(){Id=id,Name="Layer "+id});w.Rebuild();}});
            add.IsEnabled=drafts.Count==0||drafts.Max(d=>d.Id)<32;rows.Children.Add(add);
            return new ScrollViewer{Content=rows};
        }){Width=620,Height=680};
        await window.ShowDialog(this);
        if(!window.Ok)return;
        var defs=drafts.Select(d=>d with{Name=string.IsNullOrWhiteSpace(d.Name)?"Layer "+d.Id:d.Name.Trim()[..Math.Min(48,d.Name.Trim().Length)]}).ToList();
        SetNumberedLayerDefinitions(defs);
    }
    internal void SetNumberedLayerDefinitions(List<BookLayerDefinition> defs)
    {
        var step=Begin("Configure numbered map layers",new[]{"world"},session:false);
        _project.NumberedLayers=defs.Select(d=>d with{}).ToList();
        End(step);ShowNumberedLayerPicker();ShowUpperView();
    }

    internal void TestChooseNumberedLayer(int id)=>ChooseNumberedLayer(id);
    internal int[,] TestExtraLayer(int key,int id)=>ExtraLayerOf(key,id);
    internal bool TestExtraComposite=>_extraComposite!=null;
}
