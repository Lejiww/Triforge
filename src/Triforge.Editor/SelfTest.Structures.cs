using Avalonia;
using Triforge.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void StructureTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(125));
        if(Environment.GetCommandLineArgs().Contains("--references"))
        {
            foreach(int area in new[]{24,27,19,34,44,20,41,16,35,49})
            {
                var task=GameEngine.Run(()=>{
                    var grid=GameEngine.AreaMap(area);
                    var pic=new Picture(grid.GetLength(1)*16,grid.GetLength(0)*16);
                    var rows=new List<string>();
                    for(int y=0;y<grid.GetLength(0);y++)
                    {
                        var ids=new List<int>();
                        for(int x=0;x<grid.GetLength(1);x++)
                        {
                            ids.Add(grid[y,x]);
                            GameEngine.Blit(pic,Game.Graphics.TilePixels((AreaId)area,grid[y,x],false),x*16,y*16);
                        }
                        rows.Add(string.Join(" ",ids));
                    }
                    File.WriteAllLines(Path.Combine(folder,area+".txt"),rows);
                    return pic;
                });
                Pump(task);using var bmp=Controls.Bitmaps.From(task.Result);
                SavePng(bmp,Path.Combine(folder,area+".png"));
            }
            return;
        }
        w.DecorModel.Depth.Clear();
        Task action=null;MainWindow.ShapeWindow d=null;
        void Open(string style="Structures")
        {
            action=w.ShapePaint(style);Wait();d=w.Shapes;d._size.Value=1;Pump(d.Pending);
        }
        void Draw(int type,int floors,int roof,int x,int y,int a,int b,int shape=1,bool right=false)
        {
            d.HouseTool.SelectedIndex=type;d.Storeys.SelectedIndex=floors-1;d.RoofChoice.SelectedIndex=roof;
            d.Shape.SelectedIndex=shape;d.CanvasMap.TestPress(new(x,y),right);d.CanvasMap.TestDrag(new(a,b));
            d.CanvasMap.TestRelease(new(a,b));Pump(d.Pending);
            log($"DRAW {type} at {x},{y} output {d.Output.Count} extra {d.Extra.Count} buildings {Count()}");
        }
        int Count()=>d.Output.Values.Where(m=>m.Design!=null).Select(m=>m.Stamp).Distinct().Count();
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);
            d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();
        }
        void Cancel(){d.Close();Pump(action);Wait();}
        void SnapAs(string name){Wait();Snap(d,Path.Combine(folder,name+".png"));}
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        var lower=(int[,])w.OpenTiles.Clone();var upper=(int[,])w.OpenUpper.Clone();var marks=w.DecorModel.ToJson();
        if(Environment.GetCommandLineArgs().Contains("--kit"))
        {
            void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Click(w.BuildMode);Wait();d=w.Shapes;Pump(d.SamplesReady);Wait();
            Click(d.PiecesTab);Wait();
            Check(d.BuildWorkspace && d.Catalog[13].IsEffectivelyVisible && w.MapGrid.Ghost!=null,"Open Build pieces and show cursor art");
            var grid=w.MapGrid;
            void Piece(int type,int x,int y,int a,int b,bool erase=false)
            {
                Click(d.Catalog[type]);Wait();
                grid.TestPress(new(x,y),erase);grid.TestDrag(new(a,b));Pump(d.Pending);
                if(type==16 && a==12)
                {
                    log(d._count.Text);
                    Check(d.Output.Values.Count(m=>m.Piece?.Type==16)==32 && !d.ApplyButton.IsEnabled,"Roof rendered during drag");
                    Snap(w,Path.Combine(folder,"roof.png"));
                }
                grid.TestRelease(new(a,b));Pump(d.Pending);
                log(type+" "+d._count.Text);
            }
            Piece(13,15,15,15,15);
            Check(d.Output.Count==0 && !d.ApplyButton.IsEnabled,"Protect the player start from modular pieces");
            d.UndoMask();Pump(d.Pending);
            Piece(15,1,6,3,8);Piece(17,13,3,17,5);
            Check(d.Output.Values.Any(m=>m.Piece?.Type==15) && d.Output.Values.Any(m=>m.Piece?.Type==17),"Place red and thatched roof sections");
            d.UndoMask();Pump(d.Pending);d.UndoMask();Pump(d.Pending);
            void MatchVillage(int type,int ox,int oy)
            {
                Piece(type,5,5,10,8);
                Piece(13,5,9,10,9);Piece(14,6,9,6,9);Piece(14,9,9,9,9);
                Piece(18,7,9,7,9);Piece(25,7,10,7,10);
                var source=GameEngine.Run(()=>{
                    var area=GameEngine.AreaMap(24);
                    return (Game.Graphics.TilePixels((AreaId)24,52,false)[0],
                        Enumerable.Range(0,36).Select(i=>Game.Graphics.TilePixels((AreaId)24,area[oy+i/6,ox+i%6],false)).ToArray());
                });
                Pump(source);
                var (grass,original)=source.Result;
                var comparison=new Picture(200,96);
                int diff=0;
                for(int i=0;i<36;i++)
                {
                    int x=i%6,y=i/6;
                    if(y==5 && x is not (2 or 3))continue;
                    var m=d.Output[new(x+5,y+5)];
                    var tile=d.TerrainPictures[m.Crown].Select(c=>c==0?grass:c).ToArray();
                    GameEngine.Blit(comparison,original[i],x*16,y*16);
                    GameEngine.Blit(comparison,tile,104+x*16,y*16);
                    diff+=tile.Where((c,j)=>c!=original[i][j]).Count();
                }
                using var pair=Controls.Bitmaps.From(comparison);
                SavePng(pair,Path.Combine(folder,"village-"+type+".png"));
                Check(diff==0,$"Village {type} roof, walls, windows, door and steps match source pixels ({diff} differences)");
                Piece(18,7,9,7,9,true);
                Check(!d.Output.ContainsKey(new(8,9)),"Remove both panels of the door together");
                for(int i=0;i<7;i++){d.UndoMask();Pump(d.Pending);}
            }
            MatchVillage(15,10,19);MatchVillage(16,37,37);
            Piece(16,5,5,12,8);
            Piece(13,5,9,12,9);Piece(14,6,9,6,9);Piece(14,11,9,11,9);Piece(18,8,9,8,9);
            Piece(21,8,11,9,14);Piece(25,8,10,8,10);Piece(20,4,13,13,13);Piece(22,8,13,8,13);
            Piece(19,14,6,14,13);Piece(23,14,13,14,13);Piece(24,15,13,15,13);
            Check(d.Output[new(6,9)].Piece.Type==14 && d.Output[new(9,9)].Piece.Type==18 && d.HomeLots.Count==0,"Combine window and door without creating interiors");
            Check(d.Output[new(9,13)].Tile==lower[13,9] && d.Output[new(4,13)].Tile!=lower[13,4],"Arch walkable, fence solid");
            Piece(13,6,9,6,9,true);
            Check(!d.Output.ContainsKey(new(6,9)),"Right-click lifts one piece");
            d.UndoMask();Pump(d.Pending);
            Check(d.Output[new(6,9)].Piece.Type==14,"Undo erased window");
            Snap(w,Path.Combine(folder,"kit.png"));
            Click(d.ApplyButton);Pump(w.PaintCommit);Wait();
            Check(w.OpenUpper[9,6]>=0 && w.Save(),"Apply and save custom structure");
            var copy=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
            copy.Show();Pump(copy.Ready);Pump(copy.Open(copy.OpenNode));Wait();
            Check(copy.DecorModel.ToJson()==w.DecorModel.ToJson() && Same(copy.OpenUpper,w.OpenUpper),"Reopen kit with matching metadata and art");
            w=copy;
            foreach(string style in new[]{"Reset ground","Erase vegetation"})
            {
                Open(style);
                d.Shape.SelectedIndex=1;
                d.CanvasMap.TestPress(new(1,3),false);d.CanvasMap.TestDrag(new(17,14));
                d.CanvasMap.TestRelease(new(17,14));Pump(d.Pending);
                Check(d.Style==style && !d.Output.ContainsKey(new(6,9)) && !d.Canopy.ContainsKey(new(6,9)),
                    style+" protects saved modular window");
                Cancel();
            }
            Open();Draw(13,1,0,8,6,8,6,1,true);
            Check(d.Output[new(8,6)].Piece==null && d.Output.Values.Any(m=>m.Piece?.Type==16),"Rebuild neighboring eaves after removing one saved tile");
            Cancel();Open();Draw(13,1,0,1,3,17,14,1,true);Commit();
            Check(Same(lower,w.OpenTiles) && Same(upper,w.OpenUpper),"Removing pieces restores both original layers");
            Pump(w.UndoStep(true));Wait();Check(w.OpenUpper[9,6]>=0,"Undo removal restores saved structure");
            return;
        }
        Open();Check(d.Style=="Structures" && d.Shape.SelectedIndex==1,"Structures opens in rectangle mode");
        Draw(2,1,0,7,10,7,10);Draw(3,1,0,21,10,21,10);Draw(1,1,1,5,21,5,21);
        d.EntryChoice.SelectedIndex=2;Draw(0,2,2,14,19,25,23);
        SnapAs("small");
        Check(Count()==4 && d.Output[new(22,24)].Design.Door==2,"Click presets and offset door on a resized house");
        var existing=d.Output[new(22,24)];
        Draw(12,1,1,22,22,22,22);
        var restyled=d.Output[new(22,24)];
        Check(restyled.Stamp==existing.Stamp && restyled.Design==existing.Design with{Roof=1} && existing.Design.Roof==2,"Roof edit preserves building, door and floors");
        Cancel();Open();Draw(2,3,0,8,2,8,2);Check(!d.ApplyButton.IsEnabled,"Reject roof beyond the map");
        Draw(1,1,0,14,17,14,17);Check(!d.ApplyButton.IsEnabled,"Protect the player start");Cancel();
        Open();Draw(0,1,1,1,1,12,10,2);Draw(3,2,0,17,6,26,12);
        Check(Count()==2,"Fit an ellipse and a neighbouring temple in the same sketch");
        Draw(5,2,0,4,5,4,5);Check(Count()==2,"Keep the rest of the sketch while adjusting a height");Cancel();
        Open();d.FinishChoice.SelectedIndex=9;
        Draw(4,2,0,0,0,29,29);SnapAs("village");
        Check(Count()>=5 && d.Output.Values.Any(m=>m.Design?.Kind==1),"Village fits houses and shops around protected cells");
        Check(d.Output.GroupBy(t=>t.Value.Stamp).All(g=>g.Count(p=>p.Key.Y==p.Value.Foot)==2),"All village doorsteps are two tiles wide");
        Check(d.Output.Values.Select(m=>m.Design.Finish).Distinct().Count()>=3,"Local mix varies the village finish");
        Cancel();
        Open();Draw(8,1,0,1,5,6,9);d.FinishChoice.SelectedIndex=4;Draw(1,2,2,9,5,16,9);
        d.FinishChoice.SelectedIndex=7;Draw(3,3,0,19,5,28,10);
        d.FinishChoice.SelectedIndex=8;Draw(2,3,0,1,17,14,24);d.FinishChoice.SelectedIndex=1;Draw(0,2,3,17,17,27,24);
        SnapAs("styles");
        Check(Count()==5 && d.Output[new(3,10)].Design.Finish==2,"Direct woodland hut and four different finishes in one sketch");
        Cancel();
        Open();Draw(0,1,1,4,10,4,10);Draw(1,1,2,13,10,13,10);Draw(3,1,0,23,10,23,10);Draw(2,1,0,7,25,7,25);
        for(int floors=1;floors<=3;floors++)
        {
            Draw(5,floors,0,0,0,29,29);d.FinishChoice.SelectedIndex=0;Draw(7,1,0,0,0,29,29);
            var steps=d.Output.Where(t=>t.Key.Y==t.Value.Foot).ToDictionary(t=>t.Key,t=>d.TerrainPictures[t.Value.Crown]);
            var baseTiles=d.Output.ToDictionary(t=>t.Key,t=>t.Value.Tile!=t.Value.Under);
            Check(Count()==4 && steps.Count==8 && d.Output.Values.All(m=>m.Design.Floors==floors),"Four foundations at height "+floors);
            for(int style=1;style<=8;style++)
            {
                d.FinishChoice.SelectedIndex=style;Draw(7,1,0,0,0,29,29);
                Check(Count()==4 && d.Output.Count==baseTiles.Count && d.Output.All(t=>t.Value.Design.Finish==style &&
                    baseTiles[t.Key]==(t.Value.Tile!=t.Value.Under)) && steps.All(t=>t.Value.SequenceEqual(d.TerrainPictures[d.Output[t.Key].Crown])),
                    $"Style {style} keeps all four entrances and collisions at height {floors}");
                if(floors==2)SnapAs("finish"+style);
            }
        }
        Cancel();
        Open();Draw(0,1,1,1,5,6,9);Draw(1,2,2,9,5,16,9);Draw(3,3,0,19,5,28,10);
        Draw(2,3,0,1,17,14,24);Draw(0,2,3,17,17,27,24);SnapAs("town");
        Check(Count()==5,"Five independent buildings across three heights");
        d.UndoMask();Pump(d.Pending);Check(Count()==4,"Undo only the most recent uncommitted plot");
        Draw(0,2,3,17,17,27,24);
        d.FinishChoice.SelectedIndex=8;Draw(7,1,0,7,20,7,20);
        d.FinishChoice.SelectedIndex=2;Draw(7,1,0,23,20,23,20);
        d.FinishChoice.SelectedIndex=7;Draw(7,1,0,21,8,21,8);
        SnapAs("saved");
        var planned=d.Output.ToDictionary(p=>p.Key,p=>p.Value);
        Check(planned.All(t=>t.Value.Crown==d.Canopy[t.Key] && t.Value.Under==lower[t.Key.Y,t.Key.X]),"Each panel owns its upper tile and remembers its ground");
        Check(planned.All(t=>(t.Value.Tile!=t.Value.Under)==(t.Key.Y>t.Value.Foot-t.Value.Design.Depth && t.Key.Y<t.Value.Foot)),
            "Solid foundations with clear doorsteps and walk-behind upper storeys");
        Check(planned.Values.Where(m=>m.Tile!=m.Under).All(m=>d._extraTypes.GetValueOrDefault(m.Tile-BookMap.OwnBase)==1),
            "All blocking foundation panels use solid tile behaviour");
        Commit();
        var high=(int[,])w.OpenUpper.Clone();var low=(int[,])w.OpenTiles.Clone();var saved=w.DecorModel.ToJson();
        Check(planned.All(t=>high[t.Key.Y,t.Key.X]==t.Value.Crown && low[t.Key.Y,t.Key.X]==t.Value.Tile),"Applied art and collision match preview");
        Pump(w.UndoStep(true));Wait();Check(w.DecorModel.ToJson()==marks && Same(upper,w.OpenUpper) && Same(lower,w.OpenTiles),"Undo a whole town in one step");
        Pump(w.UndoStep(false));Wait();Check(w.DecorModel.ToJson()==saved && Same(high,w.OpenUpper) && Same(low,w.OpenTiles),"Redo restores the town");
        Open();Draw(0,1,0,3,10,3,10);Check(!d.ApplyButton.IsEnabled,"Reject overlap");Cancel();
        foreach(var layer in new[]{EditLayer.Upper,EditLayer.Lower})
        {
            w.SetLayer(layer);w.SetTool(PaintTool.Pencil);w.TestSetBrush(new[,]{{52}});
            w.MapGrid.TestPress(new(4,8),false);w.MapGrid.TestRelease(new(4,8));Wait();
            Check(Same(low,w.OpenTiles) && Same(high,w.OpenUpper) && saved==w.DecorModel.ToJson(),"Protect the whole house from pencil edits on "+layer);
        }
        foreach(string brush in new[]{"Wilderness","Polish field"})
        {
            Open(brush);Check(!planned.Keys.Any(p=>d.Output.ContainsKey(p) || d.Canopy.ContainsKey(p)),brush+" preserves each building");Cancel();
        }
        Check(w.Save(),"Save structures");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(saved==reload.DecorModel.ToJson() && Same(high,reload.OpenUpper) && Same(low,reload.OpenTiles),"All buildings survive reopening");
        w=reload;Open();d.FinishChoice.SelectedIndex=6;Draw(7,1,0,3,7,3,7);Commit();
        Check(!Same(high,w.OpenUpper) && Same(low,w.OpenTiles),"Restyle a saved building in place");
        Open();Draw(5,3,0,3,7,3,7);SnapAs("raised");
        Check(Count()==1 && d.Output[new(3,10)].Design.Floors==3 && d.Output[new(3,10)].Stamp==planned[new(3,10)].Stamp &&
            d.Output.Keys.Min(p=>p.Y)==1,"Raise a saved cottage in place without moving the threshold");
        Check(d.Output[new(3,10)].Design.Finish==6,"Height preserves chosen finish");
        Commit();Check(Same(low,w.OpenTiles),"Height leaves ground collision unchanged");
        Open();Draw(0,1,0,3,7,3,7,1,true);
        Check(d.Output.Count==6*9+2 && d.Output.Values.All(m=>m.Design==null),"Right-click removes only the touched building");
        Draw(6,1,0,0,0,29,29);Commit();
        Check(Same(upper,w.OpenUpper) && Same(lower,w.OpenTiles) && marks==w.DecorModel.ToJson(),"Remove buildings to recover original ground, upper art and metadata");
        Open();var tree=d._trees.First(t=>t[0,0]==174);Cancel();
        void Stamp(EditLayer layer,int[,] brush,int x,int y)
        {
            w.SetLayer(layer);w.SetTool(PaintTool.Pencil);w.TestSetBrush(brush);
            w.MapGrid.TestPress(new(x,y),false);w.MapGrid.TestRelease(new(x,y));Wait();w.SetLayer(EditLayer.Lower);
        }
        Stamp(EditLayer.Lower,tree,2,3);Stamp(EditLayer.Upper,tree,10,5);
        Stamp(EditLayer.Lower,tree,19,4);Stamp(EditLayer.Lower,new[,]{{54}},7,10);Stamp(EditLayer.Lower,new[,]{{527}},8,9);
        Stamp(EditLayer.Upper,new[,]{{198}},8,7);
        Open();Draw(0,1,1,5,5,10,8);
        Check(!d.ApplyButton.IsEnabled && d.Output.Count==0 && d.Canopy.Count==0,"Hand-authored overlay rejects the whole lot without partial clearing");
        Cancel();Pump(w.UndoStep(true));Wait();
        var native=w.DecorModel.ToJson();var nativeFloor=(int[,])w.OpenTiles.Clone();var nativeTop=(int[,])w.OpenUpper.Clone();
        Open();Check(d.ClearSite.IsChecked!=true && d.MakeHomes.IsChecked!=true,"Clearing and interiors default off");
        d.ClearSite.IsChecked=false;Draw(0,1,1,5,5,10,8);SnapAs("site-before");
        Check(!d.ApplyButton.IsEnabled && d.Output.Count==0 && d.Canopy.Count==0,"Protect scenery when clearing is off");
        d.ClearSite.IsChecked=true;Pump(d.Pending);SnapAs("site-after");
        Check(Count()==1 && d.Output[new(2,3)].Tile==52 && d.Canopy[new(13,5)]<0,"Clear entire lower and upper trees intersected by a single column");
        Check(d.Output[new(7,10)].Tile==52 && d.Output[new(8,9)].Tile==52 && !d.Output.ContainsKey(new(19,4)),"Open front step and approach, leave other tree alone");
        Draw(6,1,0,6,6,6,6);
        Check(d.Output.Count==0 && d.Canopy.Count==0,"Removing an uncommitted lot cancels all clearing");
        d.UndoMask();Pump(d.Pending);Commit();
        Check(w.OpenTiles[3,2]==52 && w.OpenUpper[5,13]<0 && w.OpenTiles[4,19]==174,"Commit only touched scenery");
        Pump(w.UndoStep(true));Wait();
        Check(native==w.DecorModel.ToJson() && Same(nativeFloor,w.OpenTiles) && Same(nativeTop,w.OpenUpper),"One undo restores trees, plants, stone, depth and both layers");
        Pump(w.UndoStep(false));Wait();Check(w.OpenUpper[5,13]<0 && w.OpenTiles[3,2]==52,"Redo clears both layers again");
        for(int i=0;i<6;i++)Pump(w.UndoStep(true));Wait();
        Check(Same(lower,w.OpenTiles) && Same(upper,w.OpenUpper),"Return to empty test lot");
        Open("Biome brush");d.Species.SelectedIndex=3;Draw(0,1,0,0,0,29,29);
        var grove=d.Output.Where(k=>k.Value.Terrain=="wild:tree").GroupBy(k=>k.Value.Stamp)
            .Select(g=>g.Select(t=>t.Key).ToArray()).ToList();
        Check(grove.Count>2,"Seed generated woodland");Commit();
        Open("Biome brush");d.Species.SelectedIndex=9;Draw(0,1,0,0,0,29,29);Commit();
        var wild=w.DecorModel.ToJson();var forest=(int[,])w.OpenTiles.Clone();var leaves=(int[,])w.OpenUpper.Clone();
        Open();d.ClearSite.IsChecked=true;Pump(d.Pending);SnapAs("woodland");Draw(4,2,0,0,0,29,29);SnapAs("settlement");
        Check(Count()>=5 && grove.Any(g=>g.Any(p=>d.Output.GetValueOrDefault(p)?.Design!=null)),"Village block fits generated woodland and boulders");
        Check(grove.All(g=>!g.Any(d.Output.ContainsKey) || g.All(d.Output.ContainsKey)),"No half-trees after clearing multiple lots");
        var footprint=d.Output.Where(k=>k.Value.Design!=null).ToDictionary(k=>k.Key,k=>k.Value);
        Commit();Check(w.Save(),"Save the cleared settlement");
        var restored=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        restored.Show();Pump(restored.Ready);Pump(restored.Open(restored.OpenNode));Wait();
        Check(footprint.All(t=>restored.OpenTiles[t.Key.Y,t.Key.X]==t.Value.Tile && restored.OpenUpper[t.Key.Y,t.Key.X]==t.Value.Crown) &&
              restored.DecorModel.ToJson()==w.DecorModel.ToJson(),"Cleared sites, doorsteps and depth survive reopening");
        restored.Close();
        Pump(w.UndoStep(true));Wait();
        Check(wild==w.DecorModel.ToJson() && Same(forest,w.OpenTiles) && Same(leaves,w.OpenUpper),"Undo the settlement and restore generated plants and biome");
        Pump(w.UndoStep(true));Pump(w.UndoStep(true));Wait();
        Open("Blend biomes");d.RegionPicker.SelectedIndex=6;Draw(0,1,0,0,0,29,29);Commit();
        Open("Hills & ramps");d.HillTool.SelectedIndex=1;Draw(0,1,0,1,1,28,22);
        d.HillTool.SelectedIndex=3;Draw(0,1,0,9,20,11,25);Commit();
        var relief=w.DecorModel.ToJson();var hill=(int[,])w.OpenTiles.Clone();var top=(int[,])w.OpenUpper.Clone();
        Open("Dirt path");Draw(0,1,0,9,16,10,19);Draw(0,1,0,9,15,22,16);Draw(0,1,0,21,14,22,15);Commit();
        relief=w.DecorModel.ToJson();hill=(int[,])w.OpenTiles.Clone();top=(int[,])w.OpenUpper.Clone();
        Open();d.FinishChoice.SelectedIndex=8;Draw(2,2,0,4,6,15,13);
        d.FinishChoice.SelectedIndex=6;Draw(3,1,0,18,7,25,12);SnapAs("summit");
        Check(Count()==2 && d.Output.Values.All(m=>m.Rise==2 && m.Surface==0),"Castle and shrine rest on a level second terrace");
        Draw(1,1,1,10,22,10,22);Check(Count()==2,"Leave the hillside ramp and cliff clear");Commit();
        Open();Draw(6,1,0,0,0,29,29);Commit();
        Check(Same(hill,w.OpenTiles) && Same(top,w.OpenUpper) && relief==w.DecorModel.ToJson(),"Recover blended hilltop and ramp after demolition");
        reload.Close();
    }
}
