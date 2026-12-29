using System.Text.Json;
using Avalonia.Platform.Storage;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ContinentWindow
    {
        private sealed record LandSettings(int Sea=50,int Roads=40,int Scenery=58,WorldGeography Shape=null);
        private sealed record Generation(string Title,WorldPreset Settings,bool MovedStart,bool Sketched);
        private sealed record WorldPreset(int Version,string Name,int Seed,int Columns,int Rows,int Size,
            LandSettings Land,Dictionary<string,bool> Options,int[][] Rates,string[] Held=null)
        {
            internal bool Valid=>Version==1 && !string.IsNullOrWhiteSpace(Name) && Name.Length<=42 &&
                Seed is >=1 and <=999999 && Columns is >=2 and <=5 && Rows is >=2 and <=5 && Size is >=0 and <=3 &&
                Land is {Sea:>=0 and <=100,Roads:>=0 and <=100,Scenery:>=0 and <=100,Shape.Valid:true} &&
                Options!=null && Held is not {Length:>128} &&
                Rates?.Length==Kinds.Length && Rates.All(row=>row?.Length is 4 or 5 && row.All(v=>v is >=0 and <=100));
        }

        private static IReadOnlyDictionary<string,LandSettings> StartingLand()
        {
            static int[] Weights(params (int kind,int weight)[] edits)
            {
                var result=Enumerable.Repeat(100,16).ToArray();
                foreach(var (kind,weight) in edits)result[kind]=weight;
                return result;
            }
            return new Dictionary<string,LandSettings>
            {
                ["Original landscape"]=new(Shape:new(Contrast:0,Detail:0,Saplings:0,Clearings:0,Lakes:0,BareGround:0,Clumping:0)),
                ["River country"]=new(40,55,60,new(40,35,60,65,6,125,55,
                    Weights((4,135),(5,200),(9,140),(12,175),(14,145)))),
                ["High mountain passes"]=new(30,20,38,new(56,88,40,68,3,85,90,
                    Weights((2,190),(3,200),(7,45),(11,195),(15,165)))),
                ["Sunlit coast"]=new(73,48,28,new(82,24,23,70,1,85,34,
                    Weights((4,20),(5,25),(6,200),(7,180),(13,185),(15,175)))),
                ["Flooded forest"]=new(62,24,88,new(68,44,82,62,4,165,78,
                    Weights((4,185),(5,135),(8,235),(10,165),(12,175),(14,200)))),
                ["Canyon country"]=new(43,24,48,new(Coast:68,Hills:83,Rain:20,Temperature:78,Rivers:3,
                    MaxTier:3,TierSpacing:70,Angle:60,RidgeWidth:150,Plants:45,Rocks:185,Contrast:95,Detail:90,Lakes:5,BareGround:47,Clumping:80)),
                ["Wooded lakes"]=new(54,34,77,new(Coast:63,Hills:50,Rain:84,Temperature:44,Rivers:5,
                    Breadth:145,Landform:2,Trees:170,Clusters:68,Plants:155,Contrast:90,Detail:85,Lakes:90,LakeSize:72,Underbrush:145,Clumping:85,Stands:75)),
                ["Open plains"]=new(20,90,26,new(22,10,48,85,2,90,12,
                    Weights((2,25),(3,60),(8,60),(9,260),(13,150)),Contrast:20,Detail:40,Lakes:15,Flowers:160,Underbrush:55,Clumping:42))
            };
        }

        private void ApplyHeight(WorldGeography s)
        {
            _angle.Value=s.Angle;_ridgeWidth.Value=s.RidgeWidth;_erosion.Value=s.Erosion;
            _worldCliffs.Value=s.Cliffs;
            _worldWeathering.Value=s.Weathering;
            _hills.Value=s.Hills;_maxTier.Value=s.MaxTier;_hillSize.Value=s.HillSize;
            _tierSpacing.Value=s.TierSpacing;_minHill.Value=s.MinHill;_rampCount.Value=s.RampCount;
        }
        private void ApplyScenery(WorldGeography s,int density)
        {
            _worldStands.Value=s.Stands;
            _worldCrystals.Value=s.Crystals;
            _worldSpacing.Value=s.Spacing;
            _flowers.Value=s.Flowers;_brushDensity.Value=s.Underbrush;_bareGround.Value=s.BareGround;_clumping.Value=s.Clumping;
            _young.Value=s.Saplings;_clearings.Value=s.Clearings;
            _detail.Value=s.Detail;_scenery.Value=density;_vines.Value=s.Vines;_trees.Value=s.Trees;
            _plants.Value=s.Plants;_verge.Value=s.Verge;
            _treeGap.Value=s.TreeGap;_clusters.Value=s.Clusters;_rocks.Value=s.Rocks;
        }
        private void ApplyLand(LandSettings land,bool mix=true)
        {
            var shape=land.Shape??WorldGeography.Standard;
            _contrast.Value=shape.Contrast;
            _temperature.Value=shape.Temperature;_landform.SelectedIndex=shape.Landform;_falls.IsChecked=shape.Falls;
            DarkCollection.SelectedIndex=shape.ClassicDark?0:1;
            _sea.Value=land.Sea;_extra.Value=land.Roads;ApplyScenery(shape,land.Scenery);
            _worldCoverage.Value=shape.Coverage;
            _worldWetlands.Value=shape.Wetlands;
            _worldShore.Value=shape.Shore;
            _worldBlend.Value=shape.Blend;
            _worldCleanup.Value=shape.Cleanup;
            _worldRoadWidth.Value=shape.RoadWidth;
            _worldBranches.Value=shape.Branches;
            _lakes.Value=shape.Lakes;_lakeSize.Value=shape.LakeSize;
            _coasts.Value=shape.Coast;ApplyHeight(shape);_rain.Value=shape.Rain;
            _rivers.Value=shape.Rivers;_breadth.Value=shape.Breadth;_bends.Value=shape.Bends;
            if(!mix)return;
            _patches.Value=shape.Patches;
            foreach(int kind in Kinds)_weights[kind].Value=shape.Weights?[kind]??100;
        }

        // Names are stable identifiers in the saved file. A preset never
        // moves the project's start or replaces the user's new world title.
        private Dictionary<string,CheckBox> SavedSwitches()=>new(){
            [nameof(Pair)]=Pair,[nameof(WalkEdges)]=WalkEdges,[nameof(Populate)]=Populate,[nameof(Residents)]=Residents};
        private WorldPreset Snapshot(string name)=>new(1,name,(int)(Seed.Value??0),Across.SelectedIndex+2,Down.SelectedIndex+2,
            Extent.SelectedIndex,new((int)_sea.Value,(int)_extra.Value,(int)_scenery.Value,ReadLandscape()),
            SavedSwitches().ToDictionary(p=>p.Key,p=>p.Value.IsChecked==true),_chances.Select(row=>(int[])row.Clone()).ToArray(),
            WorldLocks.Where(k=>k.Value.Hold.IsChecked==true).Select(k=>k.Key).ToArray());

        private void Restore(WorldPreset p,bool seed)
        {
            Across.SelectedIndex=p.Columns-2;Down.SelectedIndex=p.Rows-2;Extent.SelectedIndex=Math.Clamp(p.Size,0,Extent.ItemCount-1);
            if(seed)Seed.Value=p.Seed;

            _layoutLock=p.Land.Shape?.LayoutLock??0;
            _sceneryLock=p.Land.Shape?.SceneryLock??0;
            HoldLayout.IsChecked=_layoutLock>0;
            HoldScenery.IsChecked=_sceneryLock>0;
            ShowLocks();
            ApplyLand(p.Land);
            if(p.Held!=null)
                foreach(var (key,control) in WorldLocks)control.Hold.IsChecked=p.Held.Contains(key);
            foreach(var (key,box) in SavedSwitches())
                if(p.Options.TryGetValue(key,out bool value))box.IsChecked=value;
            if(Pair.IsChecked!=true)ShowNight.IsChecked=false;
            _chances=p.Rates.Select(row=>row.Take(4).ToArray()).ToArray();
            _loadBiome();
        }

        private void PresetPage(StackPanel page,Action preview,Triforge.Editor.Engine.DecorBook book)
        {
            var history=new List<Generation>();
            if(book.WorldHistory!=null)
                foreach(var raw in book.WorldHistory.AsEnumerable().Reverse())
                    try
                    {
                        var entry=raw.Deserialize<Generation>();
                        if(entry?.Settings?.Valid==true && !string.IsNullOrWhiteSpace(entry.Title))history.Add(entry);
                    }
                    catch(JsonException){ /* Keep older projects usable if a record is unreadable. */ }
            var historyBox=new StackPanel{Spacing=6};
            page.Children.Add(historyBox);
            var built=StartingLand();
            page.Children.Add(Section("Starting landscapes"));
            page.Children.Add(FinePrint("Try a different landscape on the same seed. These change terrain, height, scenery and biomes."));
            var styles=new ComboBox{ItemsSource=built.Keys.ToArray(),SelectedIndex=1,HorizontalAlignment=HorizontalAlignment.Stretch};
            page.Children.Add(styles);
            var tryStyle=SmallButton("Apply landscape");
            page.Children.Add(tryStyle);
            tryStyle.Click+=(_,_)=>{
                if(styles.SelectedItem is string name)ChangeTogether(()=>ApplyLand(built[name]),preview);
            };

            page.Children.Add(Section("My world presets"));
            page.Children.Add(FinePrint("Save world size, terrain, biome weights, and population across projects. The name and player start stay yours."));
            var list=new ComboBox{HorizontalAlignment=HorizontalAlignment.Stretch,PlaceholderText="Choose a saved preset"};
            var useSeed=new CheckBox{Content="Restore saved seed",IsChecked=true};
            var load=SmallButton("Load");var remove=SmallButton("Delete");
            var title=new TextBox{PlaceholderText="Preset name",MaxLength=42};
            var save=SmallButton("Save new preset");
            var notice=FinePrint("");
            var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,Children={load,remove}};
            page.Children.Add(list);page.Children.Add(useSeed);page.Children.Add(row);
            page.Children.Add(title);page.Children.Add(save);page.Children.Add(notice);
            var export=SmallButton("Export");var import=SmallButton("Import");
            var fileType=new FilePickerFileType("World settings"){Patterns=["*.json"]};
            page.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,Spacing=6,Children={export,import}});
            page.Children.Add(FinePrint("JSON presets contain generator settings and the seed. Painted tiles stay in the project."));
            export.Click+=async (_,_)=>{
                var entry=Snapshot(string.IsNullOrWhiteSpace(title.Text)?$"World {Seed.Value}":title.Text.Trim());
                if(!entry.Valid){notice.Text="Check your settings first.";return;}
                try
                {
                    var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{Title="Export world settings",
                        SuggestedFileName=$"world-{entry.Seed}.json",DefaultExtension="json",FileTypeChoices=[fileType]});
                    if(file==null)return;
                    await using var stream=await file.OpenWriteAsync();if(stream.CanSeek)stream.SetLength(0);
                    await JsonSerializer.SerializeAsync(stream,entry,new JsonSerializerOptions{WriteIndented=true});
                    notice.Text="Exported "+entry.Name;
                }
                catch(Exception e){notice.Text=e.Message;}
            };
            import.Click+=async (_,_)=>{
                try
                {
                    var files=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{Title="Preview world settings",AllowMultiple=false,FileTypeFilter=[fileType]});
                    if(files.Count!=1)return;
                    await using var stream=await files[0].OpenReadAsync();
                    var bytes=new byte[65537];
                    int length=await stream.ReadAtLeastAsync(bytes,bytes.Length,false);
                    if(length>65536)throw new InvalidDataException("This preset exceeds 64 KiB.");
                    var entry=JsonSerializer.Deserialize<WorldPreset>(bytes.AsSpan(0,length));
                    if(entry?.Valid!=true || entry.Options.Count>64)throw new InvalidDataException("Invalid world settings.");
                    ChangeTogether(()=>Restore(entry,true),preview,entry.Held==null);title.Text=entry.Name;
                    notice.Text="Previewing "+entry.Name+". Save it to keep a copy.";
                }
                catch(Exception e){notice.Text=e.Message;}
            };
            var folder=Path.Combine(PlayerFiles,"LauncherData","WorldPresets");
            ToolTip.SetTip(list,folder);
            var files=new List<(WorldPreset Entry,string File)>();
            string deleting=null;
            void CancelDelete(){deleting=null;remove.Content="Delete";}
            void Reload(string select=null)
            {
                CancelDelete();files.Clear();
                int skipped=0;
                try
                {
                    if(Directory.Exists(folder))
                    foreach(string path in Directory.EnumerateFiles(folder,"*.json"))
                    {
                        if(!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path),"N",out _))continue;
                        try
                        {
                            if(new FileInfo(path).Length>65536){skipped++;continue;}
                            var entry=JsonSerializer.Deserialize<WorldPreset>(File.ReadAllText(path));
                            if(entry?.Valid==true)files.Add((entry,path));else skipped++;
                        }
                        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){skipped++;}
                    }
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException){notice.Text=e.Message;}
                files.Sort((a,b)=>StringComparer.OrdinalIgnoreCase.Compare(a.Entry.Name,b.Entry.Name));
                list.ItemsSource=files.Select(f=>f.Entry.Name).ToArray();
                list.SelectedIndex=files.Count==0?-1:Math.Max(0,files.FindIndex(f=>f.File==select));
                list.IsEnabled=useSeed.IsEnabled=load.IsEnabled=remove.IsEnabled=files.Count>0;
                if(skipped>0)notice.Text=$"Skipped {skipped} unreadable presets.";
            }
            list.SelectionChanged+=(_,_)=>CancelDelete();
            void SaveEntry(WorldPreset entry,TextBlock message)
            {
                CancelDelete();
                string name=entry.Name;
                if(string.IsNullOrWhiteSpace(name)){message.Text="Give your preset a name.";return;}
                if(files.Any(f=>string.Equals(name,f.Entry.Name,StringComparison.OrdinalIgnoreCase)))
                {message.Text="Choose a different name to keep both presets.";return;}
                if(!entry.Valid){message.Text="Check the seed and map dimensions first.";return;}
                string path=Path.Combine(folder,Guid.NewGuid().ToString("N")+".json");
                try
                {
                    Directory.CreateDirectory(folder);
                    File.WriteAllText(path+".tmp",JsonSerializer.Serialize(entry,new JsonSerializerOptions{WriteIndented=true}));
                    File.Move(path+".tmp",path);
                    Reload(path);
                    message.Text=$"Saved {name} with seed {entry.Seed}.";
                    if(message==notice)title.Text="";
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException){message.Text=e.Message;}
            }
            save.Click+=(_,_)=>SaveEntry(Snapshot(title.Text?.Trim()),notice);
            historyBox.Children.Add(Section("Generated in this project"));
            if(history.Count==0)
                historyBox.Children.Add(FinePrint("New worlds remember their settings here. Save the project to keep them."));
            else
            {
                var source=new ComboBox{Name="GeneratedWorlds",HorizontalAlignment=HorizontalAlignment.Stretch,
                    ItemsSource=history.Select(g=>$"{g.Title} · {g.Settings.Seed}").ToArray()};
                var label=new TextBox{Name="HistoryName",PlaceholderText="Preset name",MaxLength=42};
                var info=FinePrint("");
                var message=FinePrint("");
                var restore=SmallButton("Use settings");restore.Name="RecallWorld";
                var keep=SmallButton("Save as preset");keep.Name="KeepWorld";
                historyBox.Children.Add(source);
                historyBox.Children.Add(info);
                historyBox.Children.Add(label);
                historyBox.Children.Add(new StackPanel{Orientation=Orientation.Horizontal,Spacing=5,Children={keep,restore}});
                historyBox.Children.Add(message);
                source.SelectionChanged+=(_,_)=>{
                    if(source.SelectedIndex<0)return;
                    var g=history[source.SelectedIndex];var p=g.Settings;
                    label.Text=g.Title.Length<=42?g.Title:p.Name;
                    message.Text="";
                    info.Text=$"{p.Columns} × {p.Rows} · Seed {p.Seed}"+
                        (p.Options.GetValueOrDefault("Pair")?" · Both worlds":" · Light World")+
                        (g.MovedStart?" · Start moved in original":"")+
                        (g.Sketched?" · Painted guides stay in the project.":"");
                };
                source.SelectedIndex=0;
                keep.Click+=(_,_)=>{
                    if(source.SelectedIndex>=0)
                        SaveEntry(history[source.SelectedIndex].Settings with {Name=label.Text?.Trim()},message);
                };
                restore.Click+=(_,_)=>{
                    if(source.SelectedIndex<0)return;
                    var p=history[source.SelectedIndex].Settings;
                    ChangeTogether(()=>Restore(p,true),preview,keepHeld:false);
                    message.Text=$"Restored seed {p.Seed} and settings. Title and start unchanged.";
                };
            }
            load.Click+=(_,_)=>{
                CancelDelete();
                if((uint)list.SelectedIndex>=files.Count)return;
                var p=files[list.SelectedIndex].Entry;
                ChangeTogether(()=>Restore(p,useSeed.IsChecked==true),preview,p.Held==null);
                notice.Text=$"Loaded {p.Name}  ·  seed {Seed.Value}.";
            };
            remove.Click+=(_,_)=>{
                if((uint)list.SelectedIndex>=files.Count)return;
                var item=files[list.SelectedIndex];
                if(deleting!=item.File)
                {
                    deleting=item.File;remove.Content="Confirm delete";
                    notice.Text=$"Delete {item.Entry.Name}? Your maps stay intact.";return;
                }
                try{File.Delete(item.File);notice.Text="Removed "+item.Entry.Name+".";Reload();}
                catch(Exception e) when(e is IOException or UnauthorizedAccessException){notice.Text=e.Message;}
            };
            Reload();
        }
    }
}
