using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Modding;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Side bays are seven tiles wide. The central six tiles stay walkable
    // even when a single-storey home gains stairs in a later edit.
    private static readonly (string Name,int Code)[] HomeFloors=[("Honey planks",3),("Ash planks",2),
        ("Teal planks",7),("Flagstone",9),("Rose mosaic",13)];
    private static int RoomStyle(int number,int finish,int floor,int choice)=>choice>0?choice:1+(number+finish*3+floor*2)%7;
    internal static void DressHome(List<RoomObject> objects,int kind,int finish,int number,int floor,int style,
        Action<string,int,int> visit=null,bool passage=false)
    {
        int seed=number*13+floor*7+finish*3;
        bool shop=kind==1 && floor==0;
        bool left=(seed&1)==0;
        string Pick(string a,string b)=>seed/2%2==0?a:b;
        void Place(string name,int x,int y)
        {
            if(passage && x>=19 && y<20 && y+HomeKits[name].Height>16)return;
            if(visit!=null){visit(name,x,y);return;}
            foreach(var prop in HomeKits[name].Parts)objects.Add(prop.At(x,y));
        }
        // Floors use only walkable native tiles. The mat shares its trim
        // with the rug and keeps the original two event squares exposed.
        if(floor==0 && visit==null)
        {
            objects.Add(RoomObjectBytes.Make(1,0x34,13,21,0,2));
            foreach(int x in new[]{13,18})objects.Add(RoomObjectBytes.Make(1,0x71,x,22));
        }
        string rug=style switch{
            2=>Pick("Rose runner","Jade runner"),3=>Pick("Indigo rug","Indigo runner"),
            4=>Pick("Kitchen tile","Rose rug"),5=>Pick("Jade runner","Indigo rug"),
            6=>Pick("Stone inlay","Kitchen tile"),7=>Pick("Rose runner","Indigo runner"),
            _=>Pick("Jade rug","Rose rug")};
        int layout=(seed/3+number+floor)%4;
        bool isLong=HomeKits[rug].Height==10;
        int runnerY=isLong?11:layout switch {0=>11,1=>15,_=>13};
        if(style==6 && !isLong)runnerY=13;
        Place(rug,13,runnerY);
        // Use the wall above each activity. The two stair positions and the
        // full approach stay clear even when another storey is added later.
        void Wing(string name,bool near,int y,int shift=0)
        {
            // Two pots flank the ground-floor mat. Keep the lower rows
            // inside the five free tiles beside each pot.
            int clearance=floor==0 && y+HomeKits[name].Height>24?5:7;
            int slack=clearance-HomeKits[name].Width;
            int inset=(seed/5+shift+number)% (slack+1);
            Place(name,near==left?6+inset:26-inset-HomeKits[name].Width,y);
        }
        Wing(style is 4 or 6?"Twin sconces":"Portrait",true,5);
        Wing(style is 2 or 7?"Portrait":"Twin sconces",false,5,1);

        if(shop)
        {
            // Service and stock share the rear wall. Everything below y=15
            // stays open through y=21 for wares, their buyers and the clerk.
            var (stock,shelf,service,front)=style switch{
                2=>("Dresser","Bookshelf","Tea counter","Barrel"),
                3=>("Bookshelf","Bookshelf","Display counter","Dresser"),
                4=>("Brick stove","Bottle rack","Tea service","Barrel"),
                5=>("Bottle rack","Scullery","Potion bench","Dresser"),
                6=>("Iron stove","Stockroom","Display counter","Barrel"),
                7=>("Stockroom","Bottle rack","Potion bench","Dresser"),
                _=>("Bottle rack",Pick("Bookshelf","Dresser"),"Display counter","Barrel")};
            Wing(stock,true,8);
            Wing(shelf,false,8,2);
            Wing(service,true,12);
            if(style is 3 or 4 or 7)Wing(style==4?"Tea counter":"Display counter",false,12,2);
            else if(style==6)Wing("Lamp",false,13);
            Wing(front,false,26-HomeKits[front].Height,2);
            Wing("Lamp",true,23,3);
            return;
        }

        // Compose two activity areas. Offset the furniture across the aisle
        // so beds face a seating area, worktops sit by storage and private
        // floors have a use of their own.
        (string back,string opposite,string work,string rest) use;
        if(floor==2)
            use=style switch{
                2=>("Bedside lamp","Bed","Reading corner","Dresser"),
                5=>("Herbalist shelf","Bookshelf","Washstand","Writing alcove"),
                6=>("Hearth","Stockroom","Scullery","Bed"),
                _=>("Reading alcove",Pick("Bookshelf","Dresser"),"Writing desk","Bedside lamp")};
        else if(floor==1)
            use=style switch{
                2 or 4=>("Sleeping nook","Bedside lamp","Dresser","Reading alcove"),
                3 or 5=>("Bookshelf","Four-poster nook","Writing alcove","Dresser"),
                _=>("Four-poster nook",Pick("Bookshelf","Washstand"),"Dresser",Pick("Breakfast booth","Reading alcove"))};
        else
            use=style switch{
                2=>("Sleeping nook","Four-poster nook","Dresser","Breakfast booth"),
                3=>("Reading alcove","Bookshelf","Writing alcove","Bedside lamp"),
                4=>("Hearth","Bottle rack","Breakfast booth","Baker’s bench"),
                5=>("Herbalist shelf","Bookshelf","Scullery",Pick("Bedside lamp","Writing alcove")),
                6=>("Hearth","Scullery","Stockroom","Bedside lamp"),
                7=>("Stockroom","Bottle rack","Display counter","Four-poster nook"),
                _=>("Bedside lamp",Pick("Fireside","Reading alcove"),"Dresser","Breakfast booth")};
        void Zone(bool near,string back,string front,int offset)
        {
            int y=8+(layout==offset?1:0);
            Wing(back,near,y,offset);
            int end=y+HomeKits[back].Height;
            int start=Math.Max(end+2,near?14+layout:18-layout);
            start=Math.Min((floor==0?24:25)-HomeKits[front].Height,start);
            Wing(front,near,start,3+offset);
            if(start+HomeKits[front].Height<=21 && (near || layout==2))
                Wing(style is 4 or 6 or 7?"Barrel":"Lamp",near,23,4);
        }
        Zone(true,use.back,use.work,0);
        Zone(false,use.opposite,use.rest,1);
    }

    // Mirror the little world sprites on the room preview without baking
    // them into the tiles. Each player can own a different set of upgrades.
    internal sealed partial class ShapeWindow
    {
        internal readonly ComboBox HouseLayout=Options("Layout · varied","Open room","Side room","Bent hallway","Divided suite","Winding rooms","Gallery wing");
        internal readonly ComboBox RoomAccess=Options("Doors · occasional locks","Open archways","Unlocked doors","Lock a side room");
        internal readonly ComboBox HomePlan=Options(HomeStyles.Select(s=>"Interior · "+s).ToArray());
        internal readonly ComboBox HomeFloor=Options(["Floor · match interior",..HomeFloors.Select(s=>"Floor · "+s.Name)]);
        private readonly StackPanel _homeControls=new(){Spacing=4};
        private int _homeShift;
        internal int HomePlanIndex=>Math.Max(0,HomePlan.SelectedIndex);
        internal int HomeVariation=>_homeShift+(Village?(int)(WildSeed.Value??0)%4096:0);
        private Control HomeControls()
        {
            var picture=new Image { Width=216,Height=216,Stretch=Stretch.Uniform,IsVisible=false };
            RenderOptions.SetBitmapInterpolationMode(picture,Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            var caption=Muted("Example ground floor");
            var sample=Options("House · ground floor","Shop · ground floor","Upstairs · 2F","Loft · 3F","Castle","Temple");
            int Example()=>Village?0:HouseTool.SelectedIndex switch {1=>1,2=>4,3=>5,_=>0};
            sample.SelectedIndex=Example();
            sample.IsVisible=false;
            caption.IsVisible=false;
            int ticket=0;
            bool show=false,closed=false;
            async void Preview()
            {
                int current=++ticket;
                sample.IsVisible=show;
                if(!show || closed)return;
                try
                {
                    int which=Math.Max(0,sample.SelectedIndex);
                    int kind=which switch {1=>1,4=>2,5=>3,_=>0};
                    int level=which>=4?0:Math.Max(0,which-1);
                    int look=InteriorLook(kind,0,level);
                    int finish=Village?0:HouseTool.SelectedIndex==8?2:Math.Max(0,FinishChoice.SelectedIndex);
                    var example=FurnishHome(kind,finish,HomeVariation,level,_w._ro.Get(look).FloorByte,HomePlanIndex,HomeFloor.SelectedIndex,HouseLayout.SelectedIndex!=1);
                    var doors=PartitionHome(example,kind,finish,HomeVariation,level,HouseLayout.SelectedIndex,RoomAccess.SelectedIndex);
                    if(level>0)example.Objects[0].Insert(0,HouseStairs(kind)[1]);
                    if((Village?VillageHeight:Storeys).SelectedIndex>level)example.Objects[0].Insert(0,HouseStairs(kind)[0]);
                    var room=await GameEngine.Room(look,NewHeader(_w._props.Header(look)),example);
                    if(closed || current!=ticket)return;
                    var previous=picture.Source;
                    var exit=level==0?new HomeExit(HomeWidth(kind)*4,HomeHeight(kind)*8-64):null;
                    var shown=CaveGrowth.Preview(room.Picture,new RoomRelief("home",[]){Home=doors},front:exit);
                    picture.Source=Bitmaps.Crop(shown,16,16,example.LayoutByte==0?224:480,example.LayoutByte==28?480:224);
                    (previous as IDisposable)?.Dispose();
                    caption.Text="Example  ·  "+(kind>1?(kind==2?"Castle":"Temple"):HomeStyles[RoomStyle(HomeVariation,finish,level,HomePlanIndex)])+(doors?.Lock>=0?" · Key":"");
                    caption.IsVisible=picture.IsVisible=true;
                    Avalonia.Threading.Dispatcher.UIThread.Post(()=>{
                        if(!closed && show && ticket==current && _homeControls.IsVisible)picture.BringIntoView();
                    },Avalonia.Threading.DispatcherPriority.Loaded);
                }
                catch(Exception){if(!closed && current==ticket){picture.IsVisible=false;caption.IsVisible=true;caption.Text="This example could not be drawn.";}}
            }
            Button view=null;
            view=ActionButton("Preview room",()=>{
                show=!show;view.Content=show?"Hide room":"Preview room";
                picture.IsVisible=caption.IsVisible=false;Preview();
            });
            var change=ActionButton("Vary plan",()=>{_homeShift=(_homeShift+1)%4096;show=true;view.Content="Hide room";Preview();});
            HouseLayout.SelectionChanged+=(_,_)=>{RoomAccess.IsEnabled=HouseLayout.SelectedIndex!=1;show=true;view.Content="Hide room";Preview();};
            RoomAccess.SelectionChanged+=(_,_)=>{show=true;view.Content="Hide room";Preview();};
            HomePlan.SelectionChanged+=(_,_)=>{show=true;view.Content="Hide room";Preview();};
            HomeFloor.SelectionChanged+=(_,_)=>{show=true;view.Content="Hide room";Preview();};
            sample.SelectionChanged+=(_,_)=>Preview();
            ToolTip.SetTip(sample,"Browse example floors without changing the building or its height.");
            if(Village)
            {
                WildSeed.ValueChanged+=(_,_)=>Preview();
                VillageHeight.SelectionChanged+=(_,_)=>Preview();
            }
            else
            {
                Storeys.SelectionChanged+=(_,_)=>Preview();
                FinishChoice.SelectionChanged+=(_,_)=>Preview();
                HouseTool.SelectionChanged+=(_,_)=>{sample.SelectedIndex=Example();Preview();};
            }
            MakeHomes.IsCheckedChanged+=(_,_)=>ShowHomeControls();
            Closed+=(_,_)=>{closed=true;(picture.Source as IDisposable)?.Dispose();};
            ToolTip.SetTip(HomePlan,"Choose furnishings for new homes and shops. Existing rooms keep their contents.");
            ToolTip.SetTip(HouseLayout,"Vary the rooms on each new floor. Gallery wing adds three rooms to houses and shops. The entrance, stairs and shop stay in the public hall.");
            ToolTip.SetTip(RoomAccess,"Walk up to a door to open it. Pick up a gold key on the same floor to open a private room. No dungeon key is spent.");
            RoomAccess.SelectedIndex=1;_homeControls.Children.Add(HouseLayout);_homeControls.Children.Add(RoomAccess);
            _homeControls.Children.Add(HomePlan);_homeControls.Children.Add(HomeFloor);_homeControls.Children.Add(Row(view,change));
            _homeControls.Children.Add(sample);
            _homeControls.Children.Add(caption);_homeControls.Children.Add(picture);ShowHomeControls();
            return _homeControls;
        }
        private void ShowHomeControls()
        {
            int k=HouseTool.SelectedIndex;
            _homeControls.IsVisible=Village?MakeHomes.IsChecked==true:k is 5 or 9 || MakeHomes.IsChecked==true && k is 0 or 1 or 2 or 3 or 4 or 8;
            HomePlan.IsVisible=HomeFloor.IsVisible=Village || k is not (2 or 3);
        }
    }
}
