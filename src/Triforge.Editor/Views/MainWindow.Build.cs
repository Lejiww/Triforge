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
    internal sealed partial class ShapeWindow
    {
        internal readonly bool BuildWorkspace;
        internal readonly Dictionary<int,Button> Catalog=[];
        internal readonly ComboBox BuildRegionPicker=Options(["Village",..RegionNames.Where(n=>n!="Village"),"All regions"]);
        private readonly List<Bitmap> _samples=[];
        private Bitmap _buildingGhost;
        internal readonly TextBox BuildSearch=new(){Watermark="Find a building or a part…",Name="BuildSearch"};
        internal Button PrefabTab,EditBuildTab,ResizePrefabButton;
        private static bool LandmarkPrefab(int id)=>RegionPart(id)?.Name is
            "Smart Eastern Palace frontage" or "Smart Tower of Hera frontage" or "Witch's hut" or "Lakeside cottage" or "Broken village house" or "Eastern shrine" or
            "Outcast manor" or "Outcast timber shed" or "Palace of Darkness entrance" or "Mire shrine platform";
        private static string LibraryRegion(int id)=>id switch
        {
            0 or 1 or 4 or 8=>"Village",2=>"Castle",3=>"Eastern Ruins",<0=>"All regions",_=>PieceGroup(id)
        };
        private bool InDarkWorld=>_w.LookArea is >=0x40 and <0x80;
        private static bool DarkPart(int id)=>RegionPart(id) is {Bank:>=0x40 and <0x80};
        private string ContextBuildRegion(int page)=>InDarkWorld?"Dark World":page==1?"Village":"All regions";
        private int DarkTool(bool prefab)=>Enumerable.Range(26,RegionalParts.Length)
            .Where(id=>DarkPart(id) && (prefab?LandmarkPrefab(id):!LandmarkPrefab(id)))
            .OrderByDescending(id=>RegionPart(id).Bank==_w.LookArea)
            .ThenByDescending(id=>RegionPart(id).Name.StartsWith("Outcast",StringComparison.Ordinal))
            .FirstOrDefault(prefab?0:13);
        private static bool EditCard(int id)=>id is 5 or 6 or 7 or 9 or 10 or 11 or 12;
        private Control BuildCatalog()
        {
            var cards=new WrapPanel{ItemSpacing=4,LineSpacing=4};
            var actions=new WrapPanel{ItemSpacing=4,LineSpacing=4};
            var hint=Muted("Click to place a building, or drag to choose its size.");
            var results=Muted("");
            var title=Head("Buildings");
            int page=0;
            void Card(int type,string label)
            {
                var card=Catalog[type]=new Button{Content=label,Tag=label,Width=118,MinHeight=84,Padding=new Thickness(3),
                    HorizontalContentAlignment=HorizontalAlignment.Center};
                card.Click+=(_,_)=>{
                    if((type<0 || !Building) && !ReadyToChangeTool())return;
                    Material.SelectedItem=type<0?"Bridges & tunnels":"Structures";
                    if(type<0)CrossTool.SelectedIndex=-1-type;
                    else
                    {
                        HouseTool.SelectedIndex=type;
                        if(type is 0 or 1 or 2 or 3 or 8)
                        {
                            FinishChoice.SelectedIndex=0;
                            if(type is 0 or 1)RoofChoice.SelectedIndex=type==1?2:1;
                            Shape.SelectedIndex=1;
                        }
                    }
                    RefreshGhost();_w._map.Focus();
                };
                cards.Children.Add(card);
            }
            Card(0,"Kakariko house");Card(1,"Kakariko shop");Card(8,"Woodland hut");Card(2,"Hyrule Castle");Card(3,"Sanctuary");Card(4,"Village block");
            Card(-1,"Bridge");Card(-2,"Tunnel");
            var names=PieceNames;
            foreach(int kind in Enumerable.Range(13,names.Length).OrderBy(k=>LandmarkPrefab(k)?-6:IsWallNetwork(k)?-5:IsSmartPiece(k)?-4:0))
                Card(kind,names[kind-13]);
            foreach(var (index,label) in new[]{(12,"Change roof"),(7,"Change finish"),(5,"Change height"),(10,"Open interior"),(9,"Add interiors"),(11,"Add villagers"),(6,"Remove building")})
            {
                var part=Catalog[index]=new Button{Content=label,Tag=label,MinHeight=40,Width=118};
                part.Click+=(_,_)=>{
                    if(!Building && !ReadyToChangeTool())return;
                    Material.SelectedItem="Structures";ResizeFootprint.IsChecked=false;HouseTool.SelectedIndex=index;RefreshGhost();_w._map.Focus();
                };
                actions.Children.Add(part);
            }
            ResizePrefabButton=new Button{Content="Resize footprint",MinHeight=40,Width=118};
            ResizePrefabButton.Click+=(_,_)=>{
                if(!Building && !ReadyToChangeTool())return;
                Material.SelectedItem="Structures";HouseTool.SelectedIndex=5;
                ResizeFootprint.IsChecked=true;Shape.SelectedIndex=1;RefreshGhost();_w._map.Focus();
            };
            actions.Children.Insert(0,ResizePrefabButton);
            foreach(var picker in new[]{Material,HouseTool,Storeys,RoofChoice,EntryChoice,FinishChoice,CrossTool})
                picker.SelectionChanged+=(_,_)=>RefreshGhost();
            _size.ValueChanged+=(_,_)=>{if(Building && IsWallNetwork(HouseTool.SelectedIndex))RefreshGhost();};
            PrefabTab=new Button{Content="Whole",HorizontalAlignment=HorizontalAlignment.Stretch};
            PiecesTab=new Button{Content="Parts",HorizontalAlignment=HorizontalAlignment.Stretch};
            EditBuildTab=new Button{Content="Edit",HorizontalAlignment=HorizontalAlignment.Stretch};
            var tabbar=new Grid{ColumnDefinitions=new ColumnDefinitions("*,*,*"),ColumnSpacing=4};
            tabbar.Children.Add(PrefabTab);tabbar.Children.Add(PiecesTab);tabbar.Children.Add(EditBuildTab);
            Grid.SetColumn(PiecesTab,1);Grid.SetColumn(EditBuildTab,2);
            var sculpt=new Button{Content="Sculpt hills & ramps",HorizontalAlignment=HorizontalAlignment.Stretch};
            sculpt.Click+=(_,_)=>{
                if(!ReadyToChangeTool())return;
                Material.SelectedItem="Hills & ramps";RefreshGhost();_w._map.Focus();
            };
            ToolTip.SetTip(sculpt,"Opens Terrain: hills with cliffs and ramps Link can walk.");
            BuildRegionPicker.SelectedItem=ContextBuildRegion(0);
            ToolTip.SetTip(BuildRegionPicker,"Show only one region's buildings");
            void Filter()
            {
                string region=BuildRegionPicker.SelectedItem as string??"All regions";
                string query=BuildSearch.Text?.Trim()??"";
                int visible=0;
                foreach(var (type,card) in Catalog)
                {
                    bool category=page==2?EditCard(type):page==0?
                        type is 0 or 1 or 2 or 3 or 4 or 8 || LandmarkPrefab(type):
                        type<0 || type>=13;
                    bool matches=page==2 || region=="All regions" || LibraryRegion(type)==region || LibraryRegion(type)=="All regions" || region=="Dark World" && DarkPart(type);
                    bool name=query.Length==0 || (card.Tag as string??"").Contains(query,StringComparison.OrdinalIgnoreCase) ||
                        LibraryRegion(type).Contains(query,StringComparison.OrdinalIgnoreCase);
                    card.IsVisible=category&&matches&&name;
                    if(card.IsVisible)visible++;
                }
                ResizePrefabButton.IsVisible=page==2 && (query.Length==0 || "Resize footprint".Contains(query,StringComparison.OrdinalIgnoreCase));
                if(ResizePrefabButton.IsVisible)visible++;
                cards.IsVisible=page!=2;actions.IsVisible=page==2;
                sculpt.IsVisible=page==1 && (region is "Death Mountain" or "All regions") && query.Length==0;
                BuildRegionPicker.IsVisible=page!=2;
                results.Text=visible==0?"No matching tools":$"{visible} {(page==0?"buildings":page==1?"parts":"actions")}";
            }
            void Page(int next,bool reset=false)
            {
                page=next;
                if(reset){BuildSearch.Text="";BuildRegionPicker.SelectedItem=ContextBuildRegion(next);}
                title.Text=next==0?"Whole buildings":next==1?"Parts":"Change a building";
                hint.Text=next==0?"Click to place one, or drag to choose its size.":next==1?
                    "Draw with a part or stretch it. Right-drag takes it away.":"Choose what to change, then click the building.";
                PrefabTab.Classes.Set("gold",next==0);PiecesTab.Classes.Set("gold",next==1);EditBuildTab.Classes.Set("gold",next==2);
                Filter();
            }
            BuildRegionPicker.SelectionChanged+=(_,_)=>Filter();
            BuildSearch.TextChanged+=(_,_)=>Filter();
            PrefabTab.Click+=(_,_)=>{
                if(!Building && !ReadyToChangeTool())return;
                Material.SelectedItem="Structures";Page(0,true);
                if(HouseTool.SelectedIndex>=13 && !LandmarkPrefab(HouseTool.SelectedIndex) || EditCard(HouseTool.SelectedIndex))
                    HouseTool.SelectedIndex=InDarkWorld?DarkTool(true):0;
            };
            PiecesTab.Click+=(_,_)=>{
                if(!Building && !ReadyToChangeTool())return;
                Material.SelectedItem="Structures";Page(1,true);
                if(HouseTool.SelectedIndex<13 || InDarkWorld && !DarkPart(HouseTool.SelectedIndex))HouseTool.SelectedIndex=InDarkWorld?DarkTool(false):13;
                RefreshGhost();
            };
            EditBuildTab.Click+=(_,_)=>{
                if(!Building && !ReadyToChangeTool())return;
                Material.SelectedItem="Structures";Page(2,true);HouseTool.SelectedIndex=5;ResizeFootprint.IsChecked=false;
            };
            HouseTool.SelectionChanged+=(_,_)=>{
                int type=HouseTool.SelectedIndex;
                int next=EditCard(type)?2:type>=13 && !(page==0 && LandmarkPrefab(type))?1:0;
                if(next!=page)Page(next,true);
                if(page==1 && type>=13 && BuildRegionPicker.SelectedItem is string r && r!="All regions" && r!=PieceGroup(type) && !(r=="Dark World" && DarkPart(type)))
                    BuildRegionPicker.SelectedItem=PieceGroup(type);
            };
            Page(0);
            if(InDarkWorld && HouseTool.SelectedIndex<13)HouseTool.SelectedIndex=DarkTool(true);
            return new StackPanel{Spacing=6,Children={title,tabbar,BuildSearch,BuildRegionPicker,results,sculpt,cards,actions,hint}};
        }
        private House Example(int tool,bool sample)
        {
            int kind=tool==8?0:tool;
            int width=kind==2?12:kind==3?8:6;
            int floors=sample?1:Storeys.SelectedIndex+1;
            int finish=tool==8?0:sample || FinishChoice.SelectedIndex==9?0:FinishChoice.SelectedIndex;
            int roof=tool==8||finish is 1 or 2?3:sample?tool==1?2:1:Math.Max(1,RoofChoice.SelectedIndex);
            int depth=NativePrefabDepth(kind,roof);
            return new House(0,depth+2*(floors-1),width,depth,kind,floors,roof,sample || kind>=2?0:EntryChoice.SelectedIndex,"preview",finish);
        }
        private Bitmap HouseBitmap(House house)
        {
            var tiles=DrawPrefab(house);DressStructure(tiles,house,house.Finish);
            return SpriteBitmap(tiles,house.Width*16);
        }
        private static Bitmap SpriteBitmap(uint[] tiles,int width)
        {
            var pic=new Picture(width,tiles.Length/width);
            for(int i=0;i<tiles.Length;i++)
            {
                var c=tiles[i];if(c>>24<128)continue;
                pic.Bgra[i*4]=(byte)(c>>16);pic.Bgra[i*4+1]=(byte)(c>>8);
                pic.Bgra[i*4+2]=(byte)c;pic.Bgra[i*4+3]=255;
            }
            return Bitmaps.From(pic);
        }
        private void FillCatalog()
        {
            foreach(var (type,card) in Catalog)
            {
                if(EditCard(type))continue;
                var title=card.Tag as string??card.Content as string;
                Control symbol;
                if(type>=13 || type is 0 or 1 or 2 or 3 or 8)
                {
                    var pic=type>=13?PieceBitmap(type,true):HouseBitmap(Example(type,true));_samples.Add(pic);
                    symbol=new Image{Source=pic,Height=50,Width=110,Stretch=Stretch.Uniform};
                    RenderOptions.SetBitmapInterpolationMode(symbol,BitmapInterpolationMode.None);
                }
                else symbol=Ui.Icon(type==-1?Ui.LayerUpper:type==-2?Ui.LayerLower:Ui.Grid,24,Ui.Gold);
                card.Content=new StackPanel{Children={symbol,new TextBlock{Text=title,HorizontalAlignment=HorizontalAlignment.Center,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,FontSize=12}}};
                if(type is 0 or 1 or 2 or 3 or 8)ToolTip.SetTip(card,title+" · Click to place, drag to choose its size. More choices above the map.");
                if(type>=26)ToolTip.SetTip(card,title+" • "+PieceGroup(type)+" • "+(IsSmartPiece(type)?"drag to choose its size":IsWallNetwork(type)?"joins in all four directions":IsRegionalArea(type)?"Paint area":RegionPart(type)?.Mode=="strip"?"repeats itself":"fixed size"));
            }
            RefreshGhost();
        }
        private void RefreshGhost()
        {
            if(!BuildWorkspace || _w.Shapes!=this)return;
            int tool=Building?HouseTool.SelectedIndex:Style=="Bridges & tunnels"?-1-CrossTool.SelectedIndex:-9;
            foreach(var (id,card) in Catalog)
                if(id==tool)card.Classes.Add("gold");else card.Classes.Remove("gold");
            _w._map.HidePlacedGhost=tool>=13;
            _w._map.Ghost=null;_buildingGhost?.Dispose();_buildingGhost=null;
            if(_masonry!=null && tool>=13)
            {
                _w._map.Ghost=_buildingGhost=PieceBitmap(tool,false);
                var (w,h,x,y)=Footprint(tool);
                if(IsWallNetwork(tool)){w=(int)_size.Value;h=w+2;x=w/2;y=h/2;}
                _w._map.GhostRect=new Rect(-16*x,-16*y,16*w,16*h);
            }
            else if(_masonry!=null && tool is 0 or 1 or 2 or 3 or 8)
            {
                var h=Example(tool,false);
                _w._map.Ghost=_buildingGhost=HouseBitmap(h);
                _w._map.GhostRect=new Rect(-(h.Width/2)*16,-h.Front*16,h.Width*16,(h.Front+1)*16);
            }
            _w._map.InvalidateVisual();
        }
        internal void ClearBuildingPreview()
        {
            if(!BuildWorkspace)return;
            _w._map.HidePlacedGhost=false;
            _w._map.Ghost=null;_buildingGhost?.Dispose();
            foreach(var image in _samples)image.Dispose();
        }
    }
}
