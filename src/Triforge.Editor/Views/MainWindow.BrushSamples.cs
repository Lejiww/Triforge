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
    internal sealed partial class ShapeWindow
    {
        internal Task SamplesReady;
        internal Dictionary<string,Bitmap> Samples=new();
        private static Image Swatch(Bitmap bitmap,bool compact)=>new()
        {
            Source=bitmap,Width=compact?34:68,Height=compact?26:42,
            Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center
        };

        internal Control Chip(string name)
        {
            if(!_symbols.TryGetValue(name,out var icon))return SampleRow(name);
            if(!Samples.TryGetValue(name,out var sample))return Ui.WithText((icon.Path,true),icon.Label,16);
            return Row(Swatch(sample,true),new TextBlock{Text=icon.Label,VerticalAlignment=VerticalAlignment.Center});
        }

        private Control SampleRow(string name)
        {
            var label=new TextBlock{Text=name,MaxWidth=182,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
            return name!=null && Samples.TryGetValue(name,out var sample)?Row(Swatch(sample,true),label):label;
        }

        // Samples use the current map's palette and tile art without planning a stroke or allocating map tiles.
        private async Task PrepareSamples(ShapeWindow previous)
        {
            if(previous?.SamplesReady?.IsCompletedSuccessfully==true)
            {
                Samples=previous.Samples;
                _atlas=previous._atlas;
                _regionTiles=previous._regionTiles;
                _masonry=previous._masonry;
            }
            try
            {
                if(_atlas.Squares==null)_atlas=await GameEngine.Squares(_w.LookArea);
                if(_w.Shapes!=this)return;
                static bool Regions(string name)=>NatureBrushes.ContainsKey(name) || name is "Wilderness" or "Biome brush" or "Blend biomes";
                foreach(var name in _quick.Keys.Union(_objects.Keys).OrderBy(n=>n=="Structures"?2:Regions(n)?1:0))
                {
                    try
                    {
                        if(!Samples.TryGetValue(name,out var bitmap))
                        {
                            if(name=="Structures")
                            {
                                _masonry??=await LoadMasonry();
                                if(BuildWorkspace && _w.Shapes==this)FillCatalog();
                            }
                            if(Regions(name))_regionTiles??=await LoadRegionTiles();
                            if(_w.Shapes!=this)return;
                            bitmap=Samples[name]=Bitmaps.From(SamplePicture(name));
                        }
                        if(_quick.TryGetValue(name,out var quick))
                        {
                            var stack=(StackPanel)quick.Content;
                            stack.Children[0]=Swatch(bitmap,false);
                        }
                        foreach(var b in _w._pinsRow.Children.OfType<ToggleButton>())
                            if(b.Tag as string==name)b.Content=Chip(name);
                    }
                    catch(Exception e){System.Diagnostics.Debug.WriteLine($"Brush sample {name}: {e.Message}");}
                }
                Material.ItemTemplate=new Avalonia.Controls.Templates.FuncDataTemplate<string>((name,_)=>SampleRow(name));
            }
            catch(Exception e){System.Diagnostics.Debug.WriteLine(e);}
        }

        private Picture SamplePicture(string name)
        {
            var stamp=name switch {
                "Grove"=>_trees.FirstOrDefault(),
                "Bushes & rocks"=>_shrubs.FirstOrDefault(),
                "Tile pattern" or "3 × 3 terrain"=>_w._brush,
                _=>_objects.GetValueOrDefault(name)
            };
            int cols=stamp==null?5:Math.Clamp(stamp.GetLength(1),3,8);
            int rows=stamp==null?4:Math.Clamp(stamp.GetLength(0),2,8);
            uint[] house=null;
            if(name is "Wilderness" or "Biome brush")
            {
                int tree=name=="Wilderness"?1:0;
                (cols,rows)=TreeSize(tree);
                house=WildTree(tree,0);
            }
            if(name=="Saplings")
            {
                cols=rows=3;
                house=Sapling(_w._decor.WorldPairs?.Any(pair=>pair.Dark==_w._open.Id)==true?8:0,0);
            }
            if(name is "Wildflowers" or "Ferns")cols=rows=2;
            if(name=="Structures")
            {
                cols=8;rows=6;
                house=DrawBuilding(new House(0,5,8,5,0,1,0,0,"sample",0));
            }
            var pic=new Picture(cols*16,rows*16);
            var shape=new HashSet<PixelPoint>();
            for(int y=0;y<rows;y++)for(int x=0;x<cols;x++)
                if(name=="Dirt path"?y is 1 or 2:x is >0 and <4 && y is >0 and <4)shape.Add(new(x,y));
            Hill At(int x,int y)=>new(y<3?1:0,false,0);
            var layers=name=="Hills & ramps"?new[]{1,2,3}.Select(n=>new Contour((x,y)=>At(x,y).Level>=n,range:64)).ToArray():null;
            var ramp=new Contour((x,y)=>false,true);
            uint[] Tile(int id)=>_w._openPicture.TilePictures.GetValueOrDefault(id)??(id>=0 && id<_w._tiles.Count?FieldTile(id):FieldTile(_base));
            for(int y=0;y<rows;y++)for(int x=0;x<cols;x++)
            {
                var p=new PixelPoint(x,y);
                var px=Tile(_base);
                uint[] over=null;
                if(name=="Blend terrain")
                {
                    int[] ids=new int[9];
                    var ink=new uint[9][];
                    for(int i=0;i<9;i++)
                    {
                        bool path=x+i%3+y+i/3<6;
                        ids[i]=path?Stone:Glade;
                        ink[i]=Tile(path?198:Fallback);
                    }
                    px=RegionEdge(p,ids,ink,new bool[9]);
                }
                else if(name=="Shuffle vegetation")over=Flora((x+2*y)%3==0?5:6,(x+y)%6);
                else if(name is "Erase vegetation" or "Reset ground")
                {
                    px=Tile(Fallback);
                    if(x+y<3)px=Tile(name=="Erase vegetation"?54:198);
                    else if(x+y==3)
                    {
                        var before=Tile(name=="Erase vegetation"?54:198);
                        px=(uint[])px.Clone();
                        for(int i=0;i<256;i++)
                        {
                            int d=i%16+i/16;
                            if(d<14)px[i]=before[i];
                            else if(d<17)px[i]=0xfff4faff;
                        }
                    }
                }
                else if(stamp!=null)
                {
                    int id=stamp[y%stamp.GetLength(0),x%stamp.GetLength(1)];
                    if(id>=0)px=Tile(id);
                }
                else if(name is "Wildflowers" or "Ferns")over=Flora(NatureBrushes[name],x+y*2);
                else if(name=="Meadow")px=Tile(_grass[(y*3+x+1)%_grass.Length]);
                else if(name=="Local ground" && _local.Length>0)px=Tile(_local[(x+y)%_local.Length]);
                else if(name=="Water only")px=Tile(717);
                else if(name=="Blend biomes")
                    px=RegionalFloor(x+y<4?Stone:Marsh,p,_base);
                else if(layers!=null && At(x,y).Level>0)
                {
                    var tile=new HillTile{Source=_base};
                    RenderHill(p,At(x,y),px,tile,layers,ramp,false,false);
                    px=tile.Pixels;
                }
                else if(name=="Waterfalls")
                {
                    px=Tile(y==3?717:198);
                    over=WaterfallMotion.Strip(new BookWaterfall(20,40,10,50,false,-1,-1),x,y,null,"auto:hill");
                }
                else if(name=="Bridges & tunnels")
                {
                    px=Tile(717);
                    if(y<3)over=BridgeArt(x,y,5,false);
                }
                else if(house!=null)
                {
                    over=new uint[256];
                    for(int j=0;j<16;j++)Array.Copy(house,(y*16+j)*pic.Width+x*16,over,j*16,16);
                }
                else if(shape.Contains(p) && name is "Dirt path" or "Lake" or "Cliff" or "Polish field")
                {
                    px=new uint[256];
                    for(int q=0;q<4;q++)
                    {
                        int word=Edge(p,q,shape,name=="Dirt path",name!="Cliff");
                        var pattern=_atlas.Squares[word&511];
                        var palette=_atlas.Colors[(word>>10)&7];
                        for(int i=0;i<64;i++)
                            px[((q>>1)*8+i/8)*16+(q&1)*8+i%8]=palette[pattern[i^((word&0x4000)!=0?7:0)^((word&0x8000)!=0?56:0)]];
                    }
                }
                if(over!=null)
                {
                    px=(uint[])px.Clone();
                    for(int i=0;i<256;i++)if(over[i]>>24>=128)px[i]=over[i];
                }
                GameEngine.Blit(pic,px,x*16,y*16);
            }
            return pic;
        }
    }
}
