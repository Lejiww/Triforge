using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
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
    internal sealed partial class DungeonWindow:Window
    {
        private readonly MainWindow _owner;
        private readonly bool _extend;
        internal readonly bool Cave;
        private readonly bool _rockWalls;
        internal readonly ComboBox Air=Pick("Fungal spores","Dust","Fog","Fire embers","Stardust","Enchanted magic","None","Theme atmosphere");
        internal FieldOverlay CaveOverlay=>Air.SelectedIndex switch
        {
            0=>new(AtmosphereKind.Spores,54,8,75),1=>new(AtmosphereKind.Dust,44,8,60),
            2=>new(AtmosphereKind.Fog,38,16,65),3=>new(AtmosphereKind.Embers,45,6,85),
            4=>new(AtmosphereKind.Stardust,52,5,75),5=>new(AtmosphereKind.Magic,45,5,75),7=>InteriorTheme?.Sky,_=>null
        };
        private int _look;
        internal readonly TextBox PlaceName=new(){MaxLength=40,Width=224,PlaceholderText="Dungeon name",FontWeight=FontWeight.SemiBold};
        internal readonly ComboBox Appearance=new(){Width=218};
        private readonly List<DungeonDraft.Patrol> _patrols;
        internal readonly int Bank;
        internal DungeonDraft Plan;
        internal readonly DungeonBoard Board=new();
        internal Dictionary<int,DungeonDraft.Chamber> Chambers=>Board.Preview;
        internal readonly Dictionary<string,Slider> Sliders=new();
        internal readonly NumericUpDown Seed=new(){Minimum=0,Maximum=999999,Value=7241,Increment=1,FormatString="0",Width=116};
        internal readonly ComboBox Role=Pick("Auto","Guard","Treasure","Rest");
        internal readonly ComboBox Style=Pick(["Mixed halls",..DungeonArchitecture.Styles]);
        internal readonly ComboBox LocalStyle=Pick(["Use floor style",..DungeonArchitecture.Styles]);
        internal readonly ComboBox Encounters=Pick(["Classic random",..DungeonDraft.EncounterNames]);
        internal readonly ComboBox Loot=Pick("Mixed supplies","20 rupees","3 bombs","10 arrows");
        internal readonly Button ApplyButton,RefineButton,ShuffleButton,ClearButton,UndoButton;
        internal Task Pending=Task.CompletedTask;
        internal bool Accepted;
        internal string Notice=>_warning.Text;
        internal readonly Button FitButton=new(){Content="Fit",Padding=new Thickness(11,7)};
        private readonly Grid _body=new(){ColumnDefinitions=new("236,16,*,16,310")};
        private readonly TextBlock _hint=Note("");
        private const string DrawHint="Drag to join rooms. Right-drag to erase. Gold outlines stay when you generate again.";
        private readonly TextBlock _totals=Note(""),_info=Note(""),_title=Head("Room"),_warning=Note("");
        private readonly RoomImage _image=new(){Height=300,Width=300};
        private readonly List<ToggleButton> _tools=new();
        private readonly Stack<(List<DungeonDraft> drafts,int index,int count,int seed,int size,int spread,int loops)> _history=new();
        private int _mode,_last=-1,_request;
        private bool _mute=true,_busy,_closed;
        private static ComboBox Pick(params string[] options)=>new(){ItemsSource=options,SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
        private static TextBlock Head(string text)=>new(){Text=text,FontSize=16,FontWeight=FontWeight.SemiBold,Foreground=Ui.Gold,
            TextWrapping=TextWrapping.Wrap,Margin=new(0,3,0,3)};
        private static TextBlock Note(string text)=>new(){Text=text,FontSize=12.5,Foreground=Ui.Muted,TextWrapping=TextWrapping.Wrap};
        private static StackPanel Line(params Control[] parts)
        {
            var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6};
            foreach(var child in parts)row.Children.Add(child);
            return row;
        }
        private static Button ButtonFor(string label,Action action)
        {
            var b=new Button{Content=label,Padding=new Thickness(11,7),HorizontalContentAlignment=HorizontalAlignment.Center};
            b.Click+=(_,_)=>action();return b;
        }
        private int Dial(string key)=>(int)Sliders[key].Value;
        private int KeyValue=>(int)(Seed.Value??0);
        internal DungeonWindow(MainWindow owner,string name,int look,int bank,bool extend,DungeonDraft plan,List<DungeonDraft.Patrol> patrols,bool cave=false,bool rockWalls=false)
        {
            Cave=cave;
            _rockWalls=rockWalls;
            if(cave)
            {
                Style.ItemsSource=new[]{"Mixed caverns","Open grotto","Narrow passages","Rock islands"};
                LocalStyle.ItemsSource=new[]{"Use cave style","Open grotto","Narrow passages","Rock islands"};
                Style.SelectedIndex=LocalStyle.SelectedIndex=0;
                PlaceName.PlaceholderText="Cave name";
                Direction.SelectedIndex=1;
            }
            _owner=owner;_look=look;Bank=bank;Plan=plan;_extend=extend;_patrols=patrols;
            Title=cave?"GD Editor  ·  Generate cave":"GD Editor  ·  Draw dungeon";
            Width=1240;Height=800;MinWidth=1020;MinHeight=610;Background=Ui.Bg;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
            PlaceName.Text=name;PlaceName.IsReadOnly=extend;
            PlaceName.TextChanged+=(_,_)=>{if(!_mute && !_closed && !_busy && ApplyButton!=null)Refresh();};
            var choices=owner.Looks(cave?Triforge.Modding.PlaceKind.Cave:Triforge.Modding.PlaceKind.Dungeon);
            Appearance.ItemsSource=choices.Select(p=>p.Name).ToArray();
            Appearance.SelectedIndex=choices.FindIndex(c=>c.Room==look);Appearance.IsVisible=!extend;
            Appearance.SelectionChanged+=(_,_)=>{
                if(_mute || _extend || Appearance.SelectedIndex<0)return;
                _look=choices[Appearance.SelectedIndex].Room;Refresh();
            };
            ToolTip.SetTip(Appearance,"Walls, tiles and palette for all new rooms");
            var intro=Line(PlaceName,Appearance);
            var header=new DockPanel{Margin=new(0,0,0,12)};
            _totals.VerticalAlignment=VerticalAlignment.Center;
            DockPanel.SetDock(_totals,Dock.Right);header.Children.Add(_totals);header.Children.Add(intro);
            var left=new StackPanel{Spacing=3};
            left.Children.Add(Head(cave?"Cave layout":"Floor layout"));left.Children.Add(Style);
            void Meter(string key,int value,int min,int max,bool layout=false)
            {
                var label=Note("");label.Foreground=Ui.Cream;
                var slider=Sliders[key]=new Slider{Minimum=min,Maximum=max,Value=value,TickFrequency=1,IsSnapToTickEnabled=true,MinHeight=23,Height=27};
                void Sync()=>label.Text=(key=="Rooms" && !extend?"Rooms per floor":key)+"  ·  "+Dial(key)+(max==100?"%":"");
                Sync();slider.ValueChanged+=(_,_)=>{Sync();if(_mute)return;if(layout)Generate();else Refresh();};
                left.Children.Add(label);left.Children.Add(slider);
            }
            Meter("Rooms",extend?7:cave?8:12,cave?1:2,48,true);Meter("Branching",55,0,100,true);Meter("Loops",36,0,100,true);
            left.Children.Add(Line(new TextBlock{Text="Seed",Foreground=Ui.Cream,VerticalAlignment=VerticalAlignment.Center,Width=60},Seed));
            Seed.ValueChanged+=(_,_)=>{if(!_mute)Generate();};
            if(!cave && !extend)KeyTools(left);
            left.Children.Add(Head("Inside the rooms"));
            Meter("Details",64,0,100);Meter("Enemies",cave?0:45,0,100);Meter("Treasure",cave?0:25,0,100);
            if(!cave)
            {
                left.Children.Add(Head("Challenges & carving"));
                Encounters.SelectedIndex=1;left.Children.Insert(0,Encounters);left.Children.Insert(0,Head("Encounter patterns"));
                ToolTip.SetTip(Encounters,"Choose a themed room recipe, or mix them. Classic random retains the previous furnishing model.");
                Encounters.SelectionChanged+=(_,_)=>{if(!_mute)Refresh();};
                Meter("Carving",100,0,100);Meter("Pits",45,0,100);Meter("Spikes",35,0,100);Meter("Traps",45,0,100);
                ToolTip.SetTip(Sliders["Carving"],"How many rooms have irregular walls. Lower it to mix in plain rooms.");
                ToolTip.SetTip(Sliders["Pits"],"Holes beside the ways Link must take. He falls, loses some hearts and is back at the door.");
                ToolTip.SetTip(Sliders["Spikes"],"Place real damaging floor spikes in clear pockets.");
                ToolTip.SetTip(Sliders["Traps"],"Spike blocks, large spikes and rollers. Entrances, stairs and rest rooms stay safe.");
            }
            if(cave)ToolTip.SetTip(Sliders["Details"],"Grow cave formations and shallow pools to match the theme. Zero leaves bare rock.");
            else ToolTip.SetTip(Sliders["Details"],"Dress the walls, set floor patterns and group furnishings around the aisles. Zero keeps the room bare.");
            left.Children.Add(Loot);
            AddThemes(left,choices);
            {
                Air.SelectedIndex=6;
                left.Children.Add(Head("Screen overlay"));left.Children.Add(Air);
                ToolTip.SetTip(Air,"Applied to new rooms only. Fine-tune the motion in each room’s Map properties.");
                Air.SelectionChanged+=(_,_)=>{if(!_mute)Refresh();};
            }

            Style.SelectionChanged+=(_,_)=>{if(!_mute)Refresh();};Loot.SelectionChanged+=(_,_)=>{if(!_mute)Refresh();};
            ShuffleButton=ButtonFor("Generate",()=>{Remember();_mute=true;Seed.Value=(KeyValue+1)%1000000;_mute=false;Generate();});
            RefineButton=ButtonFor("Refine",()=>{Remember();Plan.Connect();Plan.Variation++;Refresh();});
            ToolTip.SetTip(ShuffleButton,"Generate every floor around the rooms you drew. Gold outlines stay in place.");
            ToolTip.SetTip(RefineButton,"Keep the floor, reconnect any gaps and shuffle the interiors, guards and treasure.");
            left.Children.Insert(0,Line(ShuffleButton,RefineButton));
            var middle=new DockPanel();
            InitFloors(middle);
            var bar=new WrapPanel{Margin=new(0,0,0,8)};
            foreach(string text in new[]{"Draw","Erase","Inspect","Doors"})
            {
                int i=_tools.Count;
                var toggle=new ToggleButton{Content=text,Padding=new Thickness(10,7),IsChecked=i==0};
                toggle.Click+=(_,_)=>{
                    _mode=i;foreach(var t in _tools)t.IsChecked=t==toggle;
                    _hint.Text=i switch {1=>"Drag across rooms to erase them. Refine routes around the erased squares.",
                        2=>"Click a room to preview it, set its purpose or choose its own interior style.",
                        3=>"Drag between neighboring rooms to add or remove a connecting door.",_=>DrawHint};
                };
                bar.Children.Add(toggle);_tools.Add(toggle);
            }
            UndoButton=ButtonFor("Undo",Undo);
            ClearButton=ButtonFor("Clear",()=>{Remember();Board.RevealAll();FitButton.Content="Fit";Plan.Clear();Board.Selected=Plan.Start;Refresh();});
            bar.Children.Add(UndoButton);bar.Children.Add(ClearButton);
            FitButton.Click+=(_,_)=>{Board.ToggleFit();FitButton.Content=Board.Fitted?"All":"Fit";};
            ToolTip.SetTip(FitButton,"Switch between the full drawing grid and a closer view of this floor.");
            bar.Children.Add(FitButton);
            foreach(var child in bar.Children)child.Margin=new Thickness(0,0,5,3);
            var notes=_hint;notes.Text=DrawHint;
            notes.Margin=new(0,9,0,0);
            DockPanel.SetDock(bar,Dock.Top);DockPanel.SetDock(notes,Dock.Bottom);
            middle.Children.Add(bar);middle.Children.Add(notes);
            Board.Plan=plan;Board.Selected=plan.Start;Board.Stroke=Stroke;Board.Finished=()=>{_last=-1;Refresh();};
            middle.Children.Add(new Border{Child=Board,Background=Ui.MapBack,CornerRadius=new(9),Padding=new(5),ClipToBounds=true});
            var right=new StackPanel{Spacing=6};
            right.Children.Add(_title);right.Children.Add(_image);right.Children.Add(_info);right.Children.Add(_go);
            if(!extend)EntranceTools(right);
            right.Children.Add(Head("This room"));right.Children.Add(Role);right.Children.Add(LocalStyle);
            ToolTip.SetTip(LocalStyle,"Keep a specific style for this room when refining the layout.");
            LocalStyle.SelectionChanged+=(_,_)=>{
                if(_mute || LocalStyle.SelectedIndex<0 || _extend && Board.Selected==Plan.Start || !Plan.Rooms.Contains(Board.Selected))return;
                Remember();Plan.Pinned.Add(Board.Selected);
                if(LocalStyle.SelectedIndex>0)Plan.Styles[Board.Selected]=LocalStyle.SelectedIndex;
                else Plan.Styles.Remove(Board.Selected);
                Refresh();
            };
            Role.SelectionChanged+=(_,_)=>{
                if(_mute || Board.Selected==Plan.Start || !Plan.Rooms.Contains(Board.Selected) || Role.SelectedIndex<0)return;
                Remember();Plan.Paint(Board.Selected,-1,(DungeonDraft.Purpose)Role.SelectedIndex);Refresh();
            };
            right.Children.Add(Note("Inspect any room to choose its challenge."));
            right.Children.Add(Note(extend?"IN is the room you’re extending. Existing rooms stay intact. Only new doors are added at IN.":
                "IN marks the entrance. Select a gold stair and choose Follow stairs to see where it leads."));
            void Place(Control part,int col){Grid.SetColumn(part,col);_body.Children.Add(part);}
            Place(new ScrollViewer{Content=left,Padding=new Thickness(0,0,6,0)},0);Place(middle,2);Place(new ScrollViewer{Content=right},4);
            var cancel=ButtonFor("Cancel",Close);cancel.IsCancel=true;
            string applyLabel=extend?"Add rooms":cave?"Create cave":"Create dungeon";
            ApplyButton=ButtonFor(applyLabel,()=>Pending=Commit());
            ApplyButton.Classes.Add("accent");
            ApplyButton.Content=new TextBlock{Text=applyLabel,Foreground=Ui.GoldInk,FontWeight=FontWeight.SemiBold};
            var actions=Line(cancel,ApplyButton);
            var footer=new DockPanel{Margin=new(0,12,0,0)};
            _warning.VerticalAlignment=VerticalAlignment.Center;_warning.Margin=new(0,0,12,0);
            DockPanel.SetDock(actions,Dock.Right);footer.Children.Add(actions);footer.Children.Add(_warning);
            var outer=new DockPanel{Margin=new Thickness(20,16)};
            DockPanel.SetDock(header,Dock.Top);DockPanel.SetDock(footer,Dock.Bottom);
            outer.Children.Add(header);outer.Children.Add(footer);outer.Children.Add(_body);Content=outer;
            KeyDown+=(_,e)=>{if(e.Key==Key.Z && e.KeyModifiers.HasFlag(KeyModifiers.Control) && !_busy){Undo();e.Handled=true;}};
            ProtectWindow(this,()=>Accepted,"Your floor plan and settings");
            Closed+=(_,_)=>{_closed=true;_request++;_image.Set(null,null);};
            _mute=false;Generate();
        }
        private void Remember()=>_history.Push((_plans.Select(p=>p.Copy()).ToList(),_index,Count,KeyValue,Dial("Rooms"),Dial("Branching"),Dial("Loops")));
        private void Undo()
        {
            if(!_history.TryPop(out var state))return;
            Board.RevealAll();FitButton.Content="Fit";
            _mute=true;_plans.Clear();_plans.AddRange(state.drafts);FloorCount.Value=state.count;Seed.Value=state.seed;Sliders["Rooms"].Value=state.size;
            Sliders["Branching"].Value=state.spread;Sliders["Loops"].Value=state.loops;_mute=false;SwitchFloor(state.index);
        }
        private void Generate()
        {
            Board.RevealAll();FitButton.Content="Fit";
            for(int i=0;i<_plans.Count;i++)Fill(_plans[i],i);
            Refresh();
        }
        private void Stroke(int cell,bool erase,bool first)
        {
            if(_busy)return;
            if(first){_last=-1;if(erase || _mode!=2)Remember();}
            if(erase || _mode==1)Plan.Erase(cell);
            else if(_mode==2)
            {
                if(Plan.Rooms.Contains(cell))Board.Selected=cell;
            }
            else if(_mode==3)
            {
                if(Plan.Rooms.Contains(cell))
                {
                    if(_last>=0)Plan.ToggleDoor(_last,cell);
                    Board.Selected=_last=cell;
                }
                else _last=-1;
            }
            else if(Plan.Paint(cell,_last)){Board.Selected=cell;_last=cell;}
            else _last=-1;
            Refresh(false);
        }
        internal void Inspect(int p){Board.Selected=p;Refresh();}
        private void Refresh(bool render=true)
        {
            if(_closed || _busy)return;
            _request++;
            Board.Plan=Plan;UndoButton.IsEnabled=_history.Count>0;
            if(!Plan.Rooms.Contains(Board.Selected))Board.Selected=Plan.Start;
            var settings=new DungeonDraft.Settings(KeyValue,Dial("Details"),Dial("Enemies"),Dial("Treasure"),Loot.SelectedIndex,Style.SelectedIndex,
                Cave?0:Dial("Carving"),Cave?0:Dial("Pits"),Cave?0:Dial("Spikes"),Cave?0:Dial("Traps"),Cave?0:Encounters.SelectedIndex+1,InteriorTheme?.Motif??Appearance.SelectedItem as string);
            PreviewFloors(settings);
            if(_extend)
            {
                var shape=_owner._ro.Get(_look).Clone();
                int layer=shape.Doors[0].Count>0?0:shape.Doors[1].Count>0?1:2;
                shape.Doors[layer].AddRange(Chambers[Plan.Start].Shape.Doors[2]);
                Chambers[Plan.Start]=new("Existing room",shape,_owner._props.Header(_look),new(),null);
            }
            int p=Board.Selected;var room=Chambers[p];
            _mute=true;Role.SelectedIndex=(int)Plan.Role(p);Role.IsEnabled=p!=Plan.Start;
            LocalStyle.SelectedIndex=Plan.Styles.GetValueOrDefault(p);LocalStyle.IsEnabled=(!_extend || p!=Plan.Start);_mute=false;
            _go.IsVisible=Board.Stairs.TryGetValue(p,out string way);
            _go.Content="Follow stairs  "+way;
            _title.Text=$"{room.Name}  ·  {p%16+1}, {p/16+1}";
            string prize=room.Prize switch {ReceiptId.TwentyRupees=>"20 rupees",ReceiptId.FiftyRupees=>"50 rupees",
                ReceiptId.SmallKey=>"Small key",ReceiptId.TenArrows=>"10 arrows",ReceiptId.ThreeBombs=>"3 bombs",_=>null};
            int doors=room.Shape.Doors.Sum(l=>l.Count);
            _info.Text=(doors==1?"1 door":$"{doors} doors")+(prize==null?"":"   ·   "+prize)+
                (room.Guards.Count==0?"":"\n"+string.Join(", ",room.Guards.GroupBy(g=>g.Type).Select(g=>$"{g.Count()} × {System.Text.RegularExpressions.Regex.Replace(((SpriteId)g.Key).ToString(), "([a-z])([A-Z])", "$1 $2")}")));
            if(!Cave)
            {
                if(room.PitCount+room.SpikeCount+room.TrapCount>0)_info.Text+=$"\nPits {room.PitCount} · Spike patches {room.SpikeCount} · Traps {room.TrapCount}";
                ShowKeyInfo(room);
            }
            _totals.Text=$"{Plan.Rooms.Count} rooms, {Plan.Doors.Count} links, {Chambers.Values.Sum(r=>r.Guards.Count-r.TrapCount)} enemies, {Chambers.Values.Sum(r=>r.TrapCount)} traps, {Chambers.Values.Sum(r=>r.Loot.Count())} chests";
            int lost=Plan.Rooms.Count-Plan.Distances().Count;
            bool alone=Plan.Rooms.Count==1;
            string error=string.IsNullOrWhiteSpace(PlaceName.Text)?"Give this place a name.":lost>0?$"{lost} rooms are cut off. Draw a link or choose Refine.":
                alone && (!Cave || _extend || Count>1)?"Draw from the starting room or choose Generate to fill the floor.":
                !_patrols.Any(g=>g.Types.Length>0) && (Dial("Enemies")>0 || Plan.Roles.ContainsValue(DungeonDraft.Purpose.Guard))?
                    "No compatible enemies found. Set Enemies to zero and remove guard assignments.":null;
            error??=FloorProblem()??KeyRoute.Error;
            ApplyButton.IsEnabled=error==null;_warning.Foreground=error==null?Ui.Muted:Ui.Bad;
            _warning.Text=error??(Plan.Rooms.Count>Dial("Rooms")?"Your drawing takes priority over the room count.":
                "Refine shuffles this floor. Generate fills all floors. One undo step restores the project.");
            Board.InvalidateVisual();
            if(render)Pending=RenderRoom(_request,p,room);
        }
        private async Task RenderRoom(int request,int p,DungeonDraft.Chamber room)
        {
            try
            {
                await Task.Delay(90);
                if(request!=_request || _closed)return;
                var pic=await GameEngine.Room(Current.Id(p),room.Header,room.Shape);
                if(request!=_request || _closed)return;
                if(pic?.ByTheGame!=true)throw new InvalidOperationException("Room preview unavailable.");
                if(Cave && !(_extend && p==Plan.Start))
                    (room,pic)=await CaveGrowth.Fit(Current,p,room,KeyValue,Dial("Details"),InteriorTheme,pic);
                if(request!=_request || _closed)return;
                var actors=new Dictionary<byte,Bitmap>();
                foreach(byte type in room.Guards.Select(g=>g.Type).Distinct())
                {
                    var art=await _owner.SpritePreview(type);
                    if(art!=null)actors[type]=art;
                    if(request!=_request || _closed)return;
                }
                _image.ActorArt=actors;
                bool runes=false;
                if(room.Relief!=null || !(_extend && p==Plan.Start) && CaveOverlay!=null)
                {
                    var sample=CaveGrowth.Preview(pic.Picture,room.Relief);
                    if(!(_extend && p==Plan.Start) && CaveOverlay is {} sky)
                    {
                        var fx=new FieldAtmosphere();
                        fx.Render(sample.Width,sample.Height,sky,120);
                        for(int y=0;y<sample.Height;y++)fx.Composite(sample.Bgra,y*sample.Width*4,y);
                    }
                    _image.Set(Bitmaps.From(sample),room.Guards,runes);
                }
                else _image.Set(Bitmaps.From(pic.Picture),room.Guards,runes);
            }
            catch(Exception ex)
            {
                if(request!=_request || _closed)return;
                _image.Set(null,null);ApplyButton.IsEnabled=false;_warning.Text=ex.Message;
            }
        }
        private async Task Commit()
        {
            if(_busy || !ApplyButton.IsEnabled || string.IsNullOrWhiteSpace(PlaceName.Text))return;
            _busy=true;ApplyButton.IsEnabled=false;_body.IsEnabled=false;PlaceName.IsEnabled=Appearance.IsEnabled=false;_request++;
            try
            {
                int n=0,total=Levels.Sum(f=>f.Rooms.Count);
                foreach(var level in Levels)
                foreach(var (p,initial) in level.Rooms.ToArray())
                {
                    var room=initial;
                    _warning.Text=$"Checking {FloorName(level.Number)}  ·  Room {++n} of {total}…";
                    string error=await GameEngine.RoomTablesFull(level.Id(p),room.Header,room.Shape);
                    if(_closed)return;
                    if(error!=null)throw new InvalidOperationException(error);
                    var actual=await GameEngine.Room(level.Id(p),room.Header,room.Shape);
                    if(Cave && !_closed && !(_extend && p==level.Draft.Start))
                    {
                        (room,actual)=await CaveGrowth.Fit(level,p,room,KeyValue,Dial("Details"),InteriorTheme,actual);
                        level.Rooms[p]=room;
                    }
                    if(_closed)return;
                    string problem=actual?.ByTheGame==true?level.Draft.CheckPaths(p,room,actual.Attributes,_extend && p==level.Draft.Start,Thresholds(level.Id(p))):
                        "The game could not draw this room.";
                    if(level.Ways.ContainsKey(p) && StairsIn(actual) is not [{Slot:1}])
                        problem="The game could not register the stair landing.";
                    if(problem!=null)throw new InvalidOperationException($"{FloorName(level.Number)} · Room {p%16+1}, {p/16+1}. {problem}");
                }
                await PrepareEntrance();
                if(_closed)return;
                Accepted=true;Close();
            }
            catch(Exception ex)
            {
                if(_closed)return;
                _busy=false;_body.IsEnabled=true;PlaceName.IsEnabled=Appearance.IsEnabled=true;_warning.Foreground=Ui.Bad;
                _warning.Text=ex.Message;ApplyButton.IsEnabled=true;
            }
        }
        private sealed class RoomImage:Control
        {
            private Bitmap _bitmap;
            private List<RmSprite> _guards;
            internal Dictionary<byte,Bitmap> ActorArt=new();
            private bool _seals;
            private DungeonDraft.ToolSpot _spot;
            private IImage _chest;
            internal RoomImage(){RenderOptions.SetBitmapInterpolationMode(this,BitmapInterpolationMode.None);}
            internal void Set(Bitmap picture,List<RmSprite> guards,bool seals=false,DungeonDraft.ToolSpot spot=null,IImage chest=null)
            {
                _spot=spot;_chest=chest;
                _bitmap?.Dispose();_bitmap=picture;_guards=guards;_seals=seals;InvalidateVisual();
            }
            public override void Render(DrawingContext dc)
            {
                dc.FillRectangle(Ui.MapBack,new Rect(Bounds.Size));
                if(_bitmap==null)return;
                dc.DrawImage(_bitmap,new Rect(Bounds.Size));
                if(_spot!=null)
                {
                    double w=Bounds.Width/32,h=Bounds.Height/32;
                    var box=new Rect(_spot.X*w,_spot.Y*h,w,h);
                    if(_chest!=null)dc.DrawImage(_chest,box);
                    else dc.DrawRectangle(Brushes.MediumPurple,new Pen(Ui.Gold,1),box);
                }
                if(_seals)
                {
                    var pen=new Pen(Ui.Ink,1.4);
                    foreach(int x in new[]{10,15,20})
                        dc.DrawEllipse(Ui.Gold,pen,new Point((x+.5)*Bounds.Width/32,15.5*Bounds.Height/32),5,5);
                    dc.DrawRectangle(Ui.Cream,pen,new Rect(15.5*Bounds.Width/32-5,20.5*Bounds.Height/32-6,10,12),2,2);
                }
                foreach(var g in _guards)
                {
                    var at=new Point((g.X+.5)*Bounds.Width/32,(g.Y+.5)*Bounds.Height/32);
                    if(ActorArt.TryGetValue(g.Type,out var art))
                    {
                        double scale=Bounds.Width/512;
                        var size=new Size(art.PixelSize.Width*scale,art.PixelSize.Height*scale);
                        dc.DrawImage(art,new Rect(at.X-size.Width/2,at.Y-size.Height/2,size.Width,size.Height));
                    }
                    else dc.DrawEllipse(Ui.Bad,new Pen(Ui.Ink,1.5),at,4,4);
                }
            }
        }
    }
}
