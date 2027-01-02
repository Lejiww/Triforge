using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Controls;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private readonly Dictionary<string,string> _objectLabels=new();
        internal readonly Slider SmallDensity=new(){Minimum=5,Maximum=80,Value=30,TickFrequency=5,IsSnapToTickEnabled=true};
        internal readonly Slider LargeDensity=new(){Minimum=5,Maximum=80,Value=40,TickFrequency=5,IsSnapToTickEnabled=true};
        internal readonly Slider ScatterGap=new(){Minimum=1,Maximum=4,Value=1,TickFrequency=1,IsSnapToTickEnabled=true};
        internal readonly ComboBox ScatterLayout=Options("Natural clusters","Even spacing");
        internal readonly CheckBox MatchObjectGround=new(){Content="Blend stump ground",IsChecked=true};
        private StackPanel _scatterControls;
        private TextBlock _smallLabel,_largeLabel,_gapLabel;
        internal readonly HashSet<PixelPoint> BlockedCells=new();
        internal string PlacementReason;
        private bool _actorInWay;   // (refused for an event or the start: clearing the scenery would not help)
        private Button _placementFix;
        internal Button DiscardDraft;
        private readonly Dictionary<string,Button> _nativeCards=new();
        private bool NativeBuild=>BuildWorkspace && _w.VanillaOnly;
        private bool ObjectBrush=>_objects.ContainsKey(Style);
        private bool Scattering=>!NativeBuild && (ObjectBrush || Style is "Grove" or "Bushes & rocks");
        // (the brushes' own names are kept in the favorites file and by mods of older versions: only what is shown is plainer)
        private string DisplayName(string name)=>name switch
        {
            "Dirt path"=>"Path", "Structures"=>"Buildings", "Polish field"=>"Clean up edges", "Wilderness"=>"Part of the map",
            "Native field"=>"Whole map", "Blend terrain"=>"Soften edges", "Shuffle vegetation"=>"Shuffle plants",
            "Erase vegetation"=>"Erase plants", "Biome brush"=>"Biome", "Blend biomes"=>"Regions",
            _=>_objectLabels.GetValueOrDefault(name,name)
        };

        private string ObjectLabel(string kind,int[,] stamp,int index)
        {
            int h=stamp.GetLength(0),w=stamp.GetLength(1);
            string label=kind switch
            {
                "Trees & big things" when h==3 && w==3=>"Tree stump",
                "Trees & big things" when stamp.Cast<int>().Any(t=>t is 174 or 78 or 79)=>"Tree",
                "Trees & big things"=>"Large scenery",
                "Bushes & rocks" when stamp.Cast<int>().Where(t=>t>=0).All(t=>t==54)=>"Bush",
                "Bushes & rocks"=>w*h>2?"Boulder":"Small rock",
                "Buildings & doors"=>"Building",
                "Ledges & cliffs"=>"Rock ledge",
                "Water"=>"Water feature",
                _=>"Decoration"
            };
            return $"{label} {index} · {w}×{h}";
        }

        private Control ScatterControls()
        {
            _scatterControls=new StackPanel{Spacing=5,Children={
                (_smallLabel=Head("Small details · 30%")),SmallDensity,
                (_largeLabel=Head("Large objects · 40%")),LargeDensity,
                (_gapLabel=Head("Minimum gap · 1 tile")),ScatterGap,ScatterLayout,MatchObjectGround}};
            foreach(var slider in new[]{SmallDensity,LargeDensity,ScatterGap})slider.ValueChanged+=(_,_)=>{ScatterSettings();if(ApplyButton!=null)Refresh();};
            ScatterLayout.SelectionChanged+=(_,_)=>{if(ApplyButton!=null)Refresh();};
            ScatterLayout.SelectedIndex=0;
            MatchObjectGround.IsCheckedChanged+=(_,_)=>{if(ApplyButton!=null)Refresh();};
            ToolTip.SetTip(MatchObjectGround,"Blend the ground around a stump into the surface beneath it. Where Link can walk stays the same. Needs Allowed: All tiles.");
            return _scatterControls;
        }
        private void ScatterSettings()
        {
            if(_scatterControls==null)return;
            _scatterControls.IsVisible=Scattering;
            _smallLabel.Text=$"Small details · {(int)SmallDensity.Value}%";
            _largeLabel.Text=$"Large objects · {(int)LargeDensity.Value}%";
            _gapLabel.Text=$"Minimum gap · {(int)ScatterGap.Value} tile{(ScatterGap.Value==1?"":"s")}";
            bool large=Style=="Grove" || _objects.TryGetValue(Style,out var a) && a.Length>4;
            _largeLabel.IsVisible=LargeDensity.IsVisible=large;
            _smallLabel.IsVisible=SmallDensity.IsVisible=!large || Style=="Grove";
            if(Scattering)_amount.IsVisible=_density.IsVisible=false;
            if(ObjectBrush)_note.Text="Place a whole object or paint a larger area to scatter copies.";
            MatchObjectGround.IsVisible=ObjectBrush && DisplayName(Style).StartsWith("Tree stump");
            MatchObjectGround.IsEnabled=CustomField;
            MatchObjectGround.Content=CustomField?"Blend stump ground":"With the ground it has in the game";
        }

        // Remove only the uniform backdrop connected to the edge of the complete stump.
        // The native tile remains on the collision layer; a full visual tile above it
        // carries the matching ground, preserving all four native collision quadrants.
        private bool[] StumpBackdrop(int[,] stamp)
        {
            if(!CustomField || MatchObjectGround.IsChecked!=true || !DisplayName(Style).StartsWith("Tree stump"))return null;
            int width=stamp.GetLength(1)*16,height=stamp.GetLength(0)*16;
            var art=new uint[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                if(_w._openPicture.TilePictures.TryGetValue(stamp[y/16,x/16],out var px))art[y*width+x]=px[(y%16)*16+x%16];
            var edge=Enumerable.Range(0,art.Length).Where(i=>i<width || i>=art.Length-width || i%width==0 || i%width==width-1).ToArray();
            var common=edge.Where(i=>art[i]!=0).GroupBy(i=>art[i]).OrderByDescending(g=>g.Count()).FirstOrDefault();
            if(common==null || common.Count()<edge.Length/3)return null;
            uint background=common.Key;
            var mask=new bool[art.Length];var queue=new Queue<int>();
            foreach(int i in edge)if(art[i]==background && !mask[i]){mask[i]=true;queue.Enqueue(i);}
            while(queue.TryDequeue(out int i))
                foreach(int n in new[]{i%width>0?i-1:-1,i%width<width-1?i+1:-1,i-width,i+width})
                    if((uint)n<art.Length && !mask[n] && art[n]==background){mask[n]=true;queue.Enqueue(n);}
            return mask;
        }
        private void BlendStumpCell(PixelPoint p,int tile,int x,int y,int width,bool[] backdrop)
        {
            if(backdrop==null || !Output.TryGetValue(p,out var mark) || mark.Tile!=tile)return;
            var pixels=_w._openPicture.TilePictures[tile].ToArray();
            var floor=GroundPixels(_w.Painted[p.Y,p.X]);bool changed=false;
            if(floor==null)return;
            for(int i=0;i<256;i++)if(backdrop[(y*16+i/16)*width*16+x*16+i%16] && pixels[i]!=floor[i]){pixels[i]=floor[i];changed=true;}
            if(!changed)return;
            int top=Canopy[p]=Variant(pixels);
            Output[p]=mark with {Crown=top};
        }

        private void ClearDraftContents()
        {
            _generation++;
            _mask.Clear();_undo.Clear();_hillDraft.Clear();_regionDraft.Clear();_plots.Clear();
            Output.Clear();Canopy.Clear();HomeLots.Clear();_before=null;
            BlockedCells.Clear();PlacementReason=null;ApplyButton.IsEnabled=false;
            Refresh();
        }
        internal bool ReadyToChangeTool()
        {
            if(Drawing || !Pending.IsCompleted)return false;
            if(Output.Count>0 || HomeLots.Count>0)
            {
                _count.Text="Apply this preview or choose Discard draft to select another tool.";
                return false;
            }
            if(HasDraft)ClearDraftContents();
            return true;
        }

        private HashSet<PixelPoint> ActorCells()
        {
            var cells=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            if(_w._open.Kind==MapKind.Field && _w._project.Start is {Room:null} s && s.Map==_w._open.Id)cells.Add(new(s.X,s.Y));
            return cells;
        }
        private bool OpenSurface(PixelPoint p)
        {
            if(SourceTop[p.Y,p.X]>=0)return false;
            var m=SourceMarks?.GetValueOrDefault((p.Y<<16)|p.X);
            return _ground.Contains(SourceMap[p.Y,p.X]) || m?.Terrain=="auto:path" && m.Foot<=0;
        }
        private void PlacementFeedback()
        {
            if(PlacementReason==null && Output.Count==0 && _mask.Count>0 && ObjectBrush)
            {
                var a=_objects[Style];int w=a.GetLength(1),h=a.GetLength(0);
                int width=_mask.Max(p=>p.X)-_mask.Min(p=>p.X)+1,height=_mask.Max(p=>p.Y)-_mask.Min(p=>p.Y)+1;
                PlacementReason=width<w || height<h?$"{DisplayName(Style)} needs {w} × {h} tiles; this selection is {width} × {height}.":
                    BlockedCells.Count>0?$"{BlockedCells.Count} blocked tiles. Red marks show events, scenery or protected ground.":
                    "No placement at these settings. Enlarge the selection, increase density or reduce the minimum gap.";
            }
            if(PlacementReason!=null)
            {
                _count.Text=PlacementReason;
                var overlay=new Picture(_width,_height);
                foreach(var p in _mask.Concat(BlockedCells).Distinct())
                {
                    if((uint)p.X>=_width || (uint)p.Y>=_height)continue;
                    int i=(p.Y*_width+p.X)*4;bool blocked=BlockedCells.Contains(p);
                    overlay.Bgra[i]=(byte)(blocked?65:85);overlay.Bgra[i+1]=(byte)(blocked?65:190);
                    overlay.Bgra[i+2]=245;overlay.Bgra[i+3]=(byte)(blocked?205:70);
                }
                (CanvasMap.Overlay as IDisposable)?.Dispose();CanvasMap.Overlay=Bitmaps.From(overlay);_lotWarning=true;
            }
            if(ClearedBrushCells>0 && Output.Count>0)_count.Text+=$"\n{ClearedBrushCells} old scenery cells cleared (same undo step).";
            if(_placementFix!=null)_placementFix.IsVisible=PlacementReason!=null && !_actorInWay && ClearSite.IsChecked!=true && (ObjectBrush || AutoTerrain || Building);
            if(DiscardDraft!=null)DiscardDraft.IsEnabled=HasDraft || PlacementReason!=null;
            if(Inline)UpdatePaintPanel();
        }

        private Control NativeBuildCatalog()
        {
            var cards=new WrapPanel{ItemSpacing=5,LineSpacing=5};
            foreach(var (key,stamp) in _objects.Where(p=>p.Key.StartsWith("Buildings & doors") || p.Key.StartsWith("Regional piece") || p.Key.StartsWith("Ledges & cliffs") || p.Key.StartsWith("Trees & big things") || p.Key.StartsWith("Bushes & rocks")))
            {
                var card=new Button{Tag=key,Width=125,MinHeight=92,Padding=new Thickness(5),Content=DisplayName(key),
                    HorizontalContentAlignment=HorizontalAlignment.Center};
                _nativeCards[key]=card;cards.Children.Add(card);
                card.Click+=(_,_)=>{if(!ReadyToChangeTool())return;Material.SelectedItem=key;Shape.SelectedIndex=1;UpdateNativeGhost();_w._map.Focus();};
            }
            var expanded=ActionButton("More building tools…",()=>_=_w.ChooseExpandedBuildings(this));
            return new StackPanel{Spacing=8,Children={Head("Buildings and scenery"),cards,
                Muted("Click to place a piece in this map's own look. Doors that lead somewhere are made in Events."),
                expanded,Muted("Buildings of any size, walls of every region, paths and bridges. Sets Allowed to All tiles.")}};
        }
        private void FillNativeCatalog()
        {
            foreach(var (name,card) in _nativeCards)
                if(Samples.TryGetValue(name,out var sample))
                {
                    var picture=Swatch(sample,false);picture.Width=110;picture.Height=64;
                    card.Content=new StackPanel{Spacing=4,Children={picture,
                        new TextBlock{Text=DisplayName(name),FontSize=12,TextWrapping=TextWrapping.Wrap,HorizontalAlignment=HorizontalAlignment.Center}}};
                }
            UpdateNativeGhost();
        }
        private void UpdateNativeGhost()
        {
            if(!NativeBuild || _w.Shapes!=this)return;
            foreach(var (name,card) in _nativeCards)card.Classes.Set("gold",name==Style);
            if(_objects.TryGetValue(Style,out var stamp) && Samples.TryGetValue(Style,out var sample))
            {
                _w._map.Ghost=sample;
                _w._map.GhostRect=new Rect(0,0,stamp.GetLength(1)*16,stamp.GetLength(0)*16);
            }
            _w._map.InvalidateVisual();
        }
    }

    private async Task ChooseExpandedBuildings(ShapeWindow draft)
    {
        if(!draft.ReadyToChangeTool())return;
        if(!SelfTesting && await Dialogs.Ask(this,"More building tools","These need mixed tiles. Set Allowed to All tiles? What is on your maps stays as it is.","Allow all tiles","Cancel")!=0)return;
        if(Shapes!=draft)return;
        LeavePaint();SetAuthoringStyle(false);StartPaint("Structures",build:true);
    }
}
