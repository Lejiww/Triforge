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
        private readonly Dictionary<RoomTool,ToggleButton> _roomButtons=new();
        private readonly StackPanel _roomOptions=new(){Spacing=6};
        private readonly WrapPanel _roomCommands=NewRibbon("RoomToolCommands");
        private readonly ToggleButton _roomCompare=new(){Name="RoomPaintCompare",Content="Original",IsEnabled=false};
        private readonly TextBlock _roomLabel=Head("Room paint");
        private readonly Dictionary<RoomTool,RoomPiece> _selectedProp=new();
        private readonly List<RoomPiece> _roomLibrary=new();
        private readonly TextBox _findPiece=new(){PlaceholderText="Find a piece…",Name="RoomPaintSearch"};
        private readonly ToggleButton _roomCollision=new(){Name="RoomPaintCollision",Content="Collision"};
        private readonly TextBlock _roomLegend=Muted("Red blocks movement · Dark purple marks a pit · Blue marks water");
        private readonly CheckBox _allRoomStyles=new(){Name="AllRoomStyles",Content="Include other room styles",IsChecked=true};
        private readonly CheckBox _pitReturn=new(){Name="RoomPaintPitReturn",Content="Damage and return Link"};
        internal bool RoomEllipseAllowed => _roomTool!=RoomTool.Rails;
        private readonly WrapPanel _paintSwatches=new(){ItemSpacing=4,LineSpacing=4};
        private readonly Dictionary<RoomPiece,Avalonia.Media.Imaging.WriteableBitmap> _paintImages=new();
        private bool _paintValid;
        private static readonly int[] FloorIds=[0xc5,0xdb,0xca,0xd1,0xd2,0xe0,0xe1,0xe2,0xe3,0xe4,0xe5,0xe6,0xc8,0xc9,0xdf];

        private Control RoomPaintPanel()
        {
            _count.Text="Preview changes, then apply to the room.";
            OpenRoomPaint();
            _pitReturn.IsChecked=_plan.PitsHurt;
            _pitReturn.IsCheckedChanged+=(_,_)=>{
                bool hurt=_pitReturn.IsChecked==true;
                if(hurt==_plan.PitsHurt)return;
                if(_plan.HasPits)RememberRoomStroke(_plan);
                _plan=_plan.Copy();
                _plan.PitsHurt=hurt;
                DrawRoomPreview();
            };
            var controls=new WrapPanel{ItemSpacing=5,LineSpacing=4,Margin=new Thickness(10,6)};
            void Mode(int index,(string,bool) icon,string label)
            {
                var b=new ToggleButton{Name="RoomPaintShape"+index,Content=Ui.WithText(icon,label),MinHeight=34};
                b.Click+=(_,_)=>{Shape.SelectedIndex=index; UpdateRoomCursor();_w._map.Focus();};
                _modes.Add(b);
                controls.Children.Add(b);
            }
            Mode(0,Ui.Pencil,"Brush");Mode(1,Ui.Rectangle,"Rectangle");Mode(2,Ui.Ellipse,"Ellipse");
            _undoPaint=Ui.IconButton(Ui.Undo,"Undo","Undo a paint stroke (Ctrl+Z)",()=>RoomHistory(true));
            _redoPaint=Ui.IconButton(Ui.Redo,"Redo","Redo a paint stroke (Ctrl+Y)",()=>RoomHistory(false));
            _undoPaint.IsEnabled=_redoPaint.IsEnabled=false;
            controls.Children.Add(_undoPaint);controls.Children.Add(_redoPaint);
            _roomCompare.IsCheckedChanged+=(_,_)=>{
                if(_w.Shapes!=this)return;
                ShowRoomFrame();
                ApplyButton.IsEnabled=_roomCompare.IsChecked!=true && _paintValid && !Drawing;
                UpdateRoomCursor();
                _w.UpdateHint();
            };
            controls.Children.Add(_roomCompare);
            ToolTip.SetTip(_roomCollision,"Show what Link can walk on in this preview (C)");
            _roomCollision.IsChecked=_w._viewCollision;
            _roomLegend.IsVisible=_roomCollision.IsChecked==true;
            _roomCollision.IsCheckedChanged+=(_,_)=>{ShowRoomFrame();_w._map.Focus();};
            controls.Children.Add(_roomCollision);
            _roomLibrary.AddRange(_w._pieces);
            if(_range!=null && !RefreshedRoom().Same(_plan))
            {
                var refresh=ActionButton("Refresh walls & art",RefreshSavedRoom);
                refresh.Name="RoomPaintRefresh";
                ToolTip.SetTip(refresh,"Preview connected walls and source graphics for saved paint on this layer. Undo or Cancel to keep the old appearance.");
                controls.Children.Add(refresh);
            }
            if(_roomLegend.IsVisible)ShowRoomFrame();
            PaintBar=new Border{Background=Ui.Island,Child=controls};

            var grid=new WrapPanel {ItemSpacing=4,LineSpacing=4};
            void Tool(RoomTool tool,string label,(string,bool) icon)
            {
                var glyph=Ui.Icon(icon,19);
                var b=new ToggleButton{Name="RoomPaint"+tool,Width=88,Height=54,HorizontalAlignment=HorizontalAlignment.Stretch,
                    HorizontalContentAlignment=HorizontalAlignment.Center, Padding=new Thickness(2,6),
                    Content=new StackPanel{Spacing=3,Children={
                        new Border{Child=glyph,HorizontalAlignment=HorizontalAlignment.Center},
                        new TextBlock{Text=label,TextAlignment=TextAlignment.Center,FontSize=12}}}};
                Avalonia.Automation.AutomationProperties.SetName(b,label);
                b.Click+=(_,_)=>PickRoomTool(tool);
                _roomButtons.Add(tool,b); grid.Children.Add(b);
            }
            Tool(RoomTool.Walls,"Walls",("M2 4H22V20H2ZM2 12H22M8 4V12M16 4V12M12 12V20",true));
            Tool(RoomTool.Carve,"Carve",("M3 4H21V10H10V21H3ZM13 14H21V21H13Z",true));
            Tool(RoomTool.Floors,"Floors",Ui.Grid);
            Tool(RoomTool.Pits,"Pits",("M3 7L12 3L21 7V16L12 21L3 16ZM3 7L12 12L21 7M12 12V21",true));
            Tool(RoomTool.Rails,"Railings",("M3 5V20M12 5V20M21 5V20M2 8H22M2 15H22",true));
            Tool(RoomTool.Erase,"Erase",Ui.Eraser);
            Tool(RoomTool.Furniture,"Furniture",("M3 5H21V11H3ZM5 11V20M19 11V20M5 15H19",true));
            Tool(RoomTool.Debris,"Debris",("M2 18L6 11L12 13L14 19H2ZM13 8L17 3L21 7L18 11ZM17 19L19 14L22 19Z",true));
            Tool(RoomTool.Decor,"Decor",Ui.Pot);
            _size.Minimum=1;_size.Maximum=3;_size.Value=1;
            _size.ValueChanged+=(_,_)=>UpdateRoomCursor();
            Shape.SelectionChanged+=(_,_)=>UpdateRoomCursor();
            _findPiece.TextChanged+=(_,_)=>{if(PropTool)ShowPaintSwatches();};
            _allRoomStyles.IsCheckedChanged+=(_,_)=>{if(PropTool)ShowPaintSwatches();};
            ToolTip.SetTip(_allRoomStyles,"Bring in furniture and decorations with their original graphics and colors.");
            var body=new StackPanel{Spacing=6,Margin=new Thickness(0,0,6,0),Children={
                Head($"Room paint  ·  {_w.LayerName(_paintLayer)}"),grid,_roomLegend,_roomLabel,_help,_roomOptions}};
            var cancel=ActionButton("Cancel",()=>_=_w.AskCancelDraft());
            cancel.Name="RoomPaintCancel";ApplyButton.Name="RoomPaintApply";
            ApplyButton.IsEnabled=false;ApplyButton.Classes.Add("gold");
            var actions=new Grid{ColumnDefinitions=new("*,1.4*"),ColumnSpacing=6};
            cancel.HorizontalAlignment=ApplyButton.HorizontalAlignment=HorizontalAlignment.Stretch;
            Grid.SetColumn(ApplyButton,1);actions.Children.Add(cancel);actions.Children.Add(ApplyButton);
            var footer=new StackPanel{Spacing=6,Margin=new Thickness(0,8,0,0),Children={_count}};
            controls.Children.Add(actions);
            var ribbon=NewRibbon("RoomContextRibbon");
            var sizeFields=new StackPanel{Children={_dimensions,_size}};
            AddSliderPair(ribbon,sizeFields,_dimensions,_size,146,"Brush size: [ and ]");
            ribbon.Children.Add(_roomCommands);ContextBar=new Border{Background=Ui.Island,BorderBrush=Ui.Line,BorderThickness=new Thickness(0,1,0,1),Child=ribbon};
            PickRoomTool(RoomTool.Walls);
            return new Border { Padding=new Thickness(10),Background=Ui.Island,Child=new DockPanel {Children={
                Docked(footer,Dock.Bottom),new ScrollViewer{Content=body,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}}}};
        }

        internal void StartCarving()=>PickRoomTool(RoomTool.Carve);

        private void PickRoomTool(RoomTool tool)
        {
            if(_dragging)return;
            _roomTool=tool;
            foreach(var pair in _roomButtons)pair.Value.IsChecked=pair.Key==tool;
            _roomOptions.Children.Clear();_roomCommands.Children.Clear();
            _findPiece.Text="";
            _roomLabel.Text=tool switch {
                RoomTool.Walls=>"Build walls", RoomTool.Carve=>"Carve passages", RoomTool.Rails=>"Draw railings",
                RoomTool.Erase=>"Erase paint",_=>tool.ToString()};
            _help.Text=tool switch
            {
                RoomTool.Walls=>"Drag to add walls. They join nearby masonry across up to two bare tiles. Right-drag to remove your strokes.",
                RoomTool.Carve=>"Drag from floor to floor through a wall. Right-drag over a cut to restore the original wall.",
                RoomTool.Floors=>"Choose a surface, then paint. Right-drag to reveal the floor underneath.",
                RoomTool.Pits=>"Drag to cut pits. Larger square areas join into a single pit. Right-drag to fill them back in.",
                RoomTool.Rails=>"Drag a straight rail in either direction. Rectangle fences an area. Right-click to remove a run.",
                RoomTool.Erase=>"Removes what you drew on this layer. The room’s original pieces are changed in Tiles.",
                _=>"Click to place one. Drag to repeat. Right-drag to remove painted props."
            };
            if(tool==RoomTool.Pits)
            {
                _roomCommands.Children.Add(_pitReturn);
                _roomOptions.Children.Add(Muted("Applies to all pits in this room. Turn it off to fall to the room set in Map properties → Stairs & hole."));
            }
            if(tool is RoomTool.Walls or RoomTool.Carve)
            {
                var fill=ActionButton("Fill & carve",()=>FillRock(true));
                fill.Name="RoomPaintFill";
                fill.Classes.Add("gold");
                ToolTip.SetTip(fill,"Preview solid rock around doors and events, then carve walkable space. Undo restores the previous layout.");
                var clear=ActionButton("Reset walls",()=>FillRock(false));
                ToolTip.SetTip(clear,"Remove painted walls and close all cuts on this layer. Keep floors and decorations.");
                clear.Name="RoomPaintClearWalls";
                _roomCommands.Children.Add(Row(fill,clear));
                _roomOptions.Children.Add(Muted("Carve works on original and painted walls. The outer border, doors and occupied tiles stay protected."));
            }
            if(PropTool || tool==RoomTool.Floors)
            {
                if(PropTool)
                {
                    _roomOptions.Children.Add(_findPiece);
                    _roomCommands.Children.Add(_allRoomStyles);
                }
                _roomOptions.Children.Add(_paintSwatches);
                ShowPaintSwatches();
            }
            if(tool==RoomTool.Rails && Shape.SelectedIndex==2) Shape.SelectedIndex=0;
            UpdateRoomCursor();
            if(_w.Shapes==this)_w._map.Focus();
        }

        private static bool InRoomCategory(RoomPiece p,RoomTool tool)
        {
            if(tool==RoomTool.Floors)return p.Family==1 && FloorIds.Contains(p.Id);
            if(p.W>16 || p.H>16 || p.W<1 || p.H<1)return false;
            bool furniture=(p.Family,p.Id) is (1,0x3c or 0x4c or 0x4d or 0x4e or 0x4f or 0xdd)
                or (2,0x22 or 0x23 or 0x27 or 0x28 or 0x29 or 0x3e) or (3,0x5a or 0x5c or 0x5f);
            bool debris=(p.Family,p.Id) is (1,0xbb or 0x5e or 0x89) or (2,0x1c) or (3,0x48 or 0x7a);
            return tool switch {
                RoomTool.Furniture=>furniture || (p.Family,p.Id) is (2,0x20 or 0x21 or 0x24) or (1,0x39 or 0x75),
                RoomTool.Debris=>debris,
                RoomTool.Decor=>p.Kind==RoomLook.Kinds[6] && !furniture && !debris &&
                    !p.Name.Contains("unused") && (p.Family,p.Id) is not ((1,0xd7) or (3,0x2a)),
                _=>false};
        }

        private void ShowPaintSwatches()
        {
            _paintSwatches.Children.Clear();
            string find=_findPiece.Text?.Trim()??"";
            // A bedroom table uses unrelated tiles in most dungeon graphics banks.
            // Prefer the game's own examples plus room-independent masonry and lights.
            bool Compatible(RoomPiece p)=>p.Here || !PropTool ||
                (p.Family,p.Id) is (2,0x20) or (1,0x39 or 0x75 or 0xbb or 0x89 or 0x5e);
            var list=_roomLibrary.Where(p=>InRoomCategory(p,_roomTool) && (find.Length==0 || PieceMatches(p,find))
                && (_allRoomStyles.IsChecked==true || Compatible(p)))
                .OrderByDescending(p=>p.Here).ThenBy(p=>p.Name).ToList();
            if(_roomTool==RoomTool.Floors)
            {
                if(list.Count>0 && list.All(p=>p.Id!=_floorId))_floorId=list[0].Id;
            }
            else
            {
                _paintPiece=_selectedProp.GetValueOrDefault(_roomTool);
                if(!list.Contains(_paintPiece))_paintPiece=list.FirstOrDefault();
            }
            if(list.Count==0)_paintSwatches.Children.Add(Muted("No matches. Try another search or include other room styles."));
            foreach(var p in list)
            {
                if(!_paintImages.TryGetValue(p,out var bmp))
                    _paintImages[p]=bmp=Bitmaps.From(Pic(p.Rgba,p.W*8,p.H*8));
                var chip=new ToggleButton{Name=$"RoomSwatch_{p.Family}_{p.Id:X2}",Width=79,Height=80,
                    HorizontalContentAlignment=HorizontalAlignment.Center,Padding=new Thickness(2,3),
                    IsChecked=PropTool?_paintPiece==p:p.Id==_floorId,Tag=p,Content=new StackPanel{Spacing=2,Children={
                        new Border{Height=37,Child=Fitted(bmp,p.W*8,p.H*8,36),HorizontalAlignment=HorizontalAlignment.Center},
                        new TextBlock{Text=p.Name,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,FontSize=11,MaxLines=2,TextTrimming=TextTrimming.CharacterEllipsis}}}};
                ToolTip.SetTip(chip,p.Name+(p.Look!=null?$" · Keeps the art from room {p.SourceRoom:X2}":" · Uses this room’s graphics"));
                chip.Click+=(_,_)=>
                {
                    if(PropTool) _selectedProp[_roomTool]=_paintPiece=p;
                    else _floorId=p.Id;
                    foreach(var b in _paintSwatches.Children.OfType<ToggleButton>())b.IsChecked=b==chip;
                    UpdateRoomCursor();_w._map.Focus();
                };
                _paintSwatches.Children.Add(chip);
            }
            UpdateRoomCursor();
        }

        internal void UpdateRoomCursor()
        {
            if(_modes.Count<3)return;
            for(int i=0;i<_modes.Count;i++)_modes[i].IsChecked=i==Shape.SelectedIndex;
            _modes[2].IsEnabled=_roomTool!=RoomTool.Rails;
            _dimensions.IsVisible=_size.IsVisible=Shape.SelectedIndex==0 && !PropTool && _roomTool!=RoomTool.Rails;
            int n=_size.IsVisible?(int)_size.Value:1;
            _dimensions.Text=$"Brush width  ·  {n*RoomUnit} tiles";
            if(_w.Shapes!=this)return;
            _w._map.RoomSnap=RoomUnit;
            _w._map.Ghost=null;
            _w._map.HidePlacedGhost=PropTool;
            if(PropTool && _paintPiece is {} brush && _roomCompare.IsChecked!=true)
            {
                _w._map.Ghost=_paintImages[brush];
                _w._map.GhostRect=new Rect(0,0,brush.W*8,brush.H*8);
            }
            _w._map.HoverSize=PropTool && _paintPiece!=null?new PixelSize(_paintPiece.W,_paintPiece.H):new PixelSize(n*RoomUnit,n*RoomUnit);
            _w._map.HoverOffset=new PixelPoint(-n/2*RoomUnit,-n/2*RoomUnit);
            _w._statusBrush.Text=PropTool?_paintPiece?.Name??"Pick a piece":_roomTool==RoomTool.Floors?RoomLook.Name(1,_floorId):_roomLabel.Text;
            _w._statusBrush.IsVisible=true;
            _w._map.InvalidateVisual();
            _w.UpdateHint();
        }

        internal void ClearRoomPreview()
        {
            _w._map.Ghost=null;
            _w._map.HidePlacedGhost=false;
            foreach(var image in _paintImages.Values)image.Dispose();
            _paintImages.Clear();
        }

        internal void ToggleRoomCollision()=>_roomCollision.IsChecked=_roomCollision.IsChecked!=true;

        private void ShowRoomFrame()
        {
            bool preview=_roomCompare.IsChecked!=true && _paintValid;
            SetPicture(preview?_lastPreview.Picture:_original);
            var previous=CanvasMap.Overlay;
            _roomLegend.IsVisible=_roomCollision.IsChecked==true;
            CanvasMap.Overlay=_roomLegend.IsVisible
                ? Bitmaps.From(CollisionPicture((preview?_lastPreview:_w._openPicture).Attributes,_paintLayer==1))
                : null;
            (previous as IDisposable)?.Dispose();
            _w._map.InvalidateVisual();
        }
    }
}
