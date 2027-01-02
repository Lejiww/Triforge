using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private async Task CommitPopulation(ShapeWindow w)
    {
        var step=Begin("Populate map",new[]{"book"},_open,session:false);
        foreach(var e in w.Population)
        {
            e.Id=_book.NewEventId();
            _book.Events.Add(e);
        }
        End(step);
        await LoadEvents(_open);
        _state.Text=$"Placed {w.Population.Count} inhabitants · one undo step";
    }

    internal sealed partial class ShapeWindow
    {
        internal readonly List<ScriptEvent> Population=new();
        internal readonly Slider EnemyCount=new(){Minimum=0,Maximum=12,TickFrequency=1,IsSnapToTickEnabled=true};
        internal readonly Slider NpcCount=new(){Minimum=0,Maximum=8,TickFrequency=1,IsSnapToTickEnabled=true};
        internal readonly Slider BandSize=new(){Minimum=1,Maximum=5,Value=3,TickFrequency=1,IsSnapToTickEnabled=true};
        internal readonly ComboBox PopulationBiome=new(){ItemsSource=new[]{"Auto (map name)","Meadows","Woods","Crags","Highlands","Fen","Reedbeds","Dunes","Strand","Thornwood","Ash Peaks","Mire","Ruins","Crystal Fen","Volcanic badlands"},SelectedIndex=0,HorizontalAlignment=HorizontalAlignment.Stretch};
        private void PopulationWindow()
        {
            Title="GD Editor · Populate map";
            var status=Muted("");
            var theme=Muted("");
            var cancel=ActionButton("Cancel",Close);
            Content=new DockPanel{Margin=new Thickness(16),Children={
                Docked(new ScrollViewer{Width=260,Margin=new Thickness(0,0,14,0),Content=new StackPanel{Spacing=10,Children={
                    Head("Map population"),Muted("Habitat"),PopulationBiome,theme,Muted("Enemies"),EnemyCount,
                    Muted("Enemies per roaming band"),BandSize,Muted("NPCs"),NpcCount,Muted("Seed"),WildSeed,
                    Muted("Gold: enemies. Blue: friendly people who walk about. Nothing changes until you choose Put them on the map; then each is an event you can edit."),status,ApplyButton,cancel}}},Dock.Left),
                new ScrollViewer{Content=CanvasMap}}};
            void Preview()
            {
                Population.Clear();
                var field=_w._project.Map(_w._open.Id);
                var spawn=_w._project.Start;
                var exclusions=_w._book.Events.Where(e=>e.Map==_w.OpenMapKey).Select(e=>new PixelPoint(e.X,e.Y)).ToList();
                if(spawn?.Map==field.Id)exclusions.Add(new(spawn.X,spawn.Y));
                var ids=_w._work[_w.OpenKey];
                var top=_w.UpperOf(_w.OpenKey);
                var types=_w._project.TypesOf(field);
                var sites=new List<PixelPoint>();
                _w._decor.Depth.TryGetValue(_w.DepthKey,out var marks);
                for(int y=2;y<_height-2;y++)for(int x=2;x<_width-2;x++)
                {
                    int id=ids[y,x];
                    if(top[y,x]>=0 || marks?.GetValueOrDefault(y<<16|x)?.Terrain=="auto:path")continue;
                    if(id>=BookMap.OwnBase?types?.ElementAtOrDefault(id-BookMap.OwnBase)!=0:
                        id<0 || id>=_w._tiles.Count || !_w._tiles.Types(id).All(t=>t is 0 or 0x40 or 0x48 or 0x4a or 0x4b))continue;
                    var p=new PixelPoint(x,y);
                    if(exclusions.Any(q=>Distance(q,p)<=3))continue;
                    sites.Add(p);
                }
                int biome=PopulationBiome.SelectedIndex<=0?PopulationBiomeFor(field.Name):PopulationKinds[PopulationBiome.SelectedIndex-1];
                var habitat=PopulationHabitat(biome);
                theme.Text=habitat.Name;
                int seed=(int)(WildSeed.Value??0);
                Population.AddRange(PopulateBands(_w.OpenMapKey,sites,(int)EnemyCount.Value,biome,seed,(int)BandSize.Value));
                var safe=sites.Where(p=>Population.All(e=>Distance(new(e.X,e.Y),p)>5)).ToList();
                Population.AddRange(PopulatePeople(_w.OpenMapKey,safe,(int)NpcCount.Value,biome,seed));
                int enemies=Population.Count(e=>e.Pages[0].GameBehavior);
                status.Text=$"{enemies}/{(int)EnemyCount.Value} enemies · {Population.Count-enemies}/{(int)NpcCount.Value} NPCs on clear ground";
                CanvasMap.Markers=Population.Select(e=>new PixelGrid.Marker(e.X,e.Y,e.Pages[0].GameBehavior?Avalonia.Media.Colors.Gold:Avalonia.Media.Colors.LightSkyBlue,e.Pages[0].GameBehavior?"!":"N")).ToList();
                ApplyButton.IsEnabled=Population.Count>0;
            }
            EnemyCount.ValueChanged+=(_,_)=>Preview();
            BandSize.ValueChanged+=(_,_)=>Preview();
            NpcCount.ValueChanged+=(_,_)=>Preview();
            PopulationBiome.SelectionChanged+=(_,_)=>Preview();
            WildSeed.ValueChanged+=(_,_)=>Preview();
            Preview();
        }
    }
    private static readonly int[] PopulationKinds=[9,8,2,3,4,5,6,7,10,11,12,13,14,15];
    private static int PopulationBiomeFor(string name)
    {
        name=(name??"").ToLowerInvariant();
        if(name.Contains("ash peak") || name.Contains("death mountain"))return 11;
        if(name.Contains("volcan") || name.Contains("badland"))return 15;
        if(name.Contains("crystal fen"))return 14;
        if(name.Contains("ruin"))return 13;
        if(name.Contains("mire"))return 12;
        if(name.Contains("thornwood") || name.Contains("skull wood"))return 10;
        if(name.Contains("wood") || name.Contains("forest"))return 8;
        if(name.Contains("highland"))return 3;
        if(name.Contains("mountain") || name.Contains("crag") || name.Contains("cliff"))return 2;
        if(name.Contains("reed"))return 5;
        if(name.Contains("swamp") || name.Contains("fen") || name.Contains("wetland"))return 4;
        if(name.Contains("desert") || name.Contains("dune"))return 6;
        if(name.Contains("coast") || name.Contains("strand") || name.Contains("beach") || name.Contains("island"))return 7;
        return 9;
    }
    internal sealed record Habitat(string Name,SpriteId[] Enemies,SpriteId[] People);
    internal static Habitat PopulationHabitat(int biome)=>biome switch
    {
        2 or 3=>new("Mountain scavengers",[SpriteId.Deadrock,SpriteId.Raven,SpriteId.HardhatBeetle],[SpriteId.LostOldMan,SpriteId.Hobo]),
        4 or 5=>new("Wetland predators",[SpriteId.Snapdragon,SpriteId.Buzzblob,SpriteId.WalkingZora],[SpriteId.Hobo,SpriteId.KakarikoAdult]),
        6=>new("Dune hunters",[SpriteId.Leever,SpriteId.Vulture,SpriteId.Geldman],[SpriteId.LostOldMan,SpriteId.KakarikoAdult]),
        7=>new("Coastal creatures",[SpriteId.Crab,SpriteId.Octorok,SpriteId.WalkingZora],[SpriteId.Hobo,SpriteId.KakarikoAdult]),
        8=>new("Woodland marauders",[SpriteId.Octorok,SpriteId.Moblin,SpriteId.Buzzblob],[SpriteId.KakarikoAdult,SpriteId.SweepingLady]),
        10=>new("Thornwood raiders",[SpriteId.Moblin,SpriteId.Hinox,SpriteId.Snapdragon],[SpriteId.Hobo,SpriteId.LostOldMan]),
        11 or 15=>new("Wasteland beasts",[SpriteId.Deadrock,SpriteId.Raven,SpriteId.MiniHelmasaur],[SpriteId.LostOldMan,SpriteId.Hobo]),
        12 or 14=>new("Mire stalkers",[SpriteId.Snapdragon,SpriteId.Buzzblob,SpriteId.Moblin],[SpriteId.Hobo,SpriteId.LostOldMan]),
        13=>new("Ruins patrol",[SpriteId.BlueSwordSoldier,SpriteId.GreenSpearSoldier,SpriteId.BlueArcher],[SpriteId.LostOldMan,SpriteId.KakarikoAdult]),
        _=>new("Roadside patrol",[SpriteId.GreenSwordSoldier,SpriteId.BlueSwordSoldier,SpriteId.GreenSpearSoldier],[SpriteId.KakarikoAdult,SpriteId.SweepingLady,SpriteId.Hobo])
    };
    private static int Distance(PixelPoint a,PixelPoint b)=>Math.Max(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));
    internal static List<ScriptEvent> PopulateBands(string map,IEnumerable<PixelPoint> sites,int wanted,int biome,int seed,int bandSize=3)
    {
        var pool=sites.Distinct().OrderBy(p=>p.Y).ThenBy(p=>p.X).ToList();
        var rng=new Random(seed);
        var habitat=PopulationHabitat(biome);
        var result=new List<ScriptEvent>();
        bandSize=Math.Clamp(bandSize,1,5);
        int band=0;
        while(wanted>result.Count && pool.Count>0)
        {
            var center=pool[rng.Next(pool.Count)];
            var neighbors=pool.Where(p=>Distance(p,center)<=5).OrderBy(_=>rng.Next()).ToList();
            int size=Math.Min(bandSize,wanted-result.Count);
            int placed=0;
            int lead=rng.Next(habitat.Enemies.Length);
            band++;
            foreach(var p in new[]{center}.Concat(neighbors))
            {
                if(placed>=size)break;
                if(result.Any(e=>Distance(new(e.X,e.Y),p)<=1))continue;
                var sprite=habitat.Enemies[(lead+placed)%habitat.Enemies.Length];
                result.Add(new(){Name=$"{habitat.Name} {band}: {sprite}",Map=map,X=p.X,Y=p.Y,
                    Pages=[new EventPage{Sprite=(int)sprite,GameBehavior=true,Trigger=EventTrigger.Call}]});
                placed++;
            }
            pool.RemoveAll(p=>Distance(p,center)<=5 || result.Any(e=>Distance(new(e.X,e.Y),p)<=2));
        }
        return result;
    }
    internal static List<ScriptEvent> PopulatePeople(string map,IEnumerable<PixelPoint> sites,int wanted,int biome,int seed)
    {
        var rng=new Random(unchecked(seed+8419));
        var habitat=PopulationHabitat(biome);
        var result=new List<ScriptEvent>();
        foreach(var p in sites.Distinct().OrderBy(p=>p.Y).ThenBy(p=>p.X).OrderBy(_=>rng.Next()))
        {
            if(result.Count>=wanted)break;
            if(result.Any(e=>Distance(new(e.X,e.Y),p)<=4))continue;
            var sprite=habitat.People[rng.Next(habitat.People.Length)];
            result.Add(new(){Name=$"Traveler {result.Count+1}: {sprite}",Map=map,X=p.X,Y=p.Y,
                Pages=[new EventPage{Sprite=(int)sprite,GameBehavior=false,Trigger=EventTrigger.Action,Move=EventMove.Random,
                    Stepping=true,Commands=[EventCommand.Say("Safe travels!")]}]});
        }
        return result;
    }
}
