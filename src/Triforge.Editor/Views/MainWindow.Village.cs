using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal bool Village {get;}
        internal string VillageStatus="";
        internal readonly Slider VillageCount=new(){Minimum=1,Maximum=12,Value=5,TickFrequency=1,IsSnapToTickEnabled=true};
        internal readonly ComboBox VillageTheme=Options("Woodland hamlet","Market village","Stone village","Local mix");
        internal readonly ComboBox Streets=Options("Village green","Market street","Winding lanes","Follow terrain");
        internal readonly CheckBox FrontGardens=new(){Content="Plant front gardens",IsChecked=true};
        internal readonly ComboBox VillageHeight=Options("Single storey","Up to 2 storeys","Up to 3 storeys");
        internal readonly CheckBox VillageShop=new(){Content="Include a shop",IsChecked=false};
        internal PixelRect? VillageArea;
        private PixelPoint? _villageCentre;
        private readonly string _villageKey=Guid.NewGuid().ToString("N");
        private readonly HashSet<PixelPoint> _villagePaths=new(),_villageEntries=new();
        internal readonly List<PixelPoint> VillageDoors=new();
        internal readonly HashSet<PixelPoint> VillageMain=new();
        internal bool NewStreet;

        // This is a separate tool. It shares the tile preview, building renderer
        // and single-step commit with Structures, without changing the paint brush.
        private void VillageWindow()
        {
            Title="GD Editor  ·  Generate village";
            Width=1080;Height=790;
            ApplyButton.Classes.Add("accent");
            ApplyButton.Content=new TextBlock{Text="Apply village",Foreground=Ui.GoldInk,FontWeight=FontWeight.Bold};
            ApplyButton.IsEnabled=false;
            var cancel=ActionButton("Cancel",Close);cancel.IsCancel=true;
            var grid=new CheckBox{Content="Grid"};
            grid.IsCheckedChanged+=(_,_)=>CanvasMap.ShowGrid=grid.IsChecked==true;
            var count=Head("");
            var location=Muted("");
            Button reset=null;
            reset=ActionButton("Whole map",()=>Select(null,null));
            var shuffle=ActionButton("New seed",()=>WildSeed.Value=Random.Shared.Next(10000000));
            WildSeed.Width=130;
            VillageHeight.SelectedIndex=1;
            ToolTip.SetTip(ClearSite,"Clear whole trees and smaller plants where buildings and paths need room.");
            void DrawBoundary(PixelRect? r)
            {
                var old=CanvasMap.Overlay;
                CanvasMap.Overlay=null;
                (old as IDisposable)?.Dispose();
                if(r is not {} a)return;
                // Keep the outline narrow so it doesn't obscure the outer lots.
                int scale=Math.Clamp(1024/Math.Max(_width,_height),1,8);
                var img=new Picture(_width*scale,_height*scale);
                void Edge(int x,int y)
                {
                    int i=(y*_width*scale+x)*4;
                    img.Bgra[i]=96;img.Bgra[i+1]=194;img.Bgra[i+2]=255;img.Bgra[i+3]=205;
                }
                for(int x=a.X*scale;x<a.Right*scale;x++){Edge(x,a.Y*scale);Edge(x,a.Bottom*scale-1);}
                for(int y=a.Y*scale;y<a.Bottom*scale;y++){Edge(a.X*scale,y);Edge(a.Right*scale-1,y);}
                CanvasMap.Overlay=Bitmaps.From(img);
            }
            void Select(PixelRect? area,PixelPoint? centre)
            {
                VillageArea=area;_villageCentre=centre;
                location.Text=area is {} a?$"Drawn area  ·  {a.Width} × {a.Height}":centre is {} c?$"Near tile {c.X}, {c.Y}":"Whole map  ·  automatic";
                reset.IsEnabled=area!=null || centre!=null;
                DrawBoundary(area);
                Refresh();
            }
            void UpdateCount()=>count.Text=$"Buildings  ·  {(int)VillageCount.Value}";
            UpdateCount();
            VillageCount.ValueChanged+=(_,_)=>{UpdateCount();Refresh();};
            ToolTip.SetTip(Streets,"Plan around a shared green, a market row or a winding lane. Tight sites follow existing roads.");
            ToolTip.SetTip(FrontGardens,"Plant walkable flowers and grass on bare ground beside new homes.");
            Streets.SelectionChanged+=(_,_)=>Refresh();
            FrontGardens.IsCheckedChanged+=(_,_)=>Refresh();
            VillageTheme.SelectionChanged+=(_,_)=>Refresh();
            VillageHeight.SelectionChanged+=(_,_)=>Refresh();
            WildSeed.ValueChanged+=(_,_)=>Refresh();
            ClearSite.IsCheckedChanged+=(_,_)=>Refresh();
            VillageShop.IsCheckedChanged+=(_,_)=>Refresh();
            MakeHomes.IsCheckedChanged+=(_,_)=>{ResidentOption();Refresh();};
            People.IsCheckedChanged+=(_,_)=>Refresh();
            ResidentOption();
            ToolTip.SetTip(MakeHomes,"Generate a furnished room on every floor, with stairs and exits linked to the street.");
            var tools=new StackPanel{Spacing=6,Margin=new Thickness(0,0,12,0),Children={
                new TextBlock{Text="Generate village",FontSize=20,Classes={"title"}},
                Muted(_w._open.Name+"  ·  Ground"),
                Head("Location"),location,
                Muted("Click near the village centre or drag a building area. Paths can extend to the nearest main road."),
                Row(reset,shuffle),Head("Street plan"),Streets,count,VillageCount,
                Head("Architecture"),VillageTheme,VillageHeight,VillageShop,FrontGardens,ClearSite,MakeHomes,People,HomeControls(),
                Row(Head("Layout seed"),WildSeed),Head("Roads & entrances"),_count
            }};
            var left=new DockPanel{Width=298,Margin=new Thickness(0,0,12,0),Children={
                Docked(new Border{Padding=new Thickness(0,10,0,0),Child=Row(cancel,ApplyButton)},Dock.Bottom),
                new ScrollViewer{Content=tools,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}}};
            var bar=new DockPanel{Margin=new Thickness(0,0,0,8),Children={
                Docked(Row(grid,ActionButton("−",()=>CanvasMap.Scale/=1.3),ActionButton("+",()=>CanvasMap.Scale*=1.3)),Dock.Right),
                Head($"Preview  ·  {_width} × {_height}")}};
            var canvas=new Border{Background=Ui.MapBack,Padding=new Thickness(8),CornerRadius=new CornerRadius(10),
                Child=new ScrollViewer{Content=CanvasMap,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
            Content=new DockPanel{Margin=new Thickness(18),Children={Docked(left,Dock.Left),Docked(bar,Dock.Top),canvas}};
            CanvasMap.CellPressed+=(p,right)=>{
                if(right){_dragging=false;Select(null,null);return;}
                _dragging=true;_anchor=p;_generation++;ApplyButton.IsEnabled=false;
            };
            CanvasMap.CellDragged+=p=>{if(_dragging)DrawBoundary(Span(_anchor,p));};
            CanvasMap.CellReleased+=p=>{
                if(!_dragging)return;
                _dragging=false;
                if(p==_anchor)Select(null,p);else Select(Span(_anchor,p),null);
            };
            Closed+=(_,_)=>{_generation++;(CanvasMap.Overlay as IDisposable)?.Dispose();CanvasMap.Bitmap?.Dispose();};
            Select(null,null);
        }
    }
}
