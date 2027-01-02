using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // A field's native water, banks and custom art use the same graphics bank.
    private const int NightLook=0x6c;

    internal static PixelPoint PortalPoint(Continent light,Continent dark,int n)
    {
        // Prefer a quiet side trail with the same usable landing on both
        // planes. Keep the clues out of roads and the spawn clearing.
        var origin=light.Origin(n);
        var hub=light.Hubs[n];
        bool Safe(Continent land,PixelPoint p)=>!land.Water.Contains(p) &&
            land.Rise[p.Y,p.X]==0 && !land.Ramps.Contains(p) && !land.Approaches.Contains(p);
        var possible=new List<(PixelPoint p,int score)>();
        for(int dy=-9;dy<=7;dy++)for(int dx=-9;dx<=9;dx++)
        {
            var at=new PixelPoint(hub.X+dx,hub.Y+dy);
            int d=Math.Abs(dx)+Math.Abs(dy);
            if(d<5 || d>11 || at.X-origin.X<4 || at.X-origin.X>=light.Wide(n)-4 ||
                at.Y-origin.Y<4 || at.Y-origin.Y>=light.Tall(n)-7)continue;
            bool ok=true;
            for(int j=-1;j<=3 && ok;j++)for(int i=-1;i<=1;i++)
            {
                var q=new PixelPoint(at.X+i,at.Y+j);
                if(!Safe(light,q) || !Safe(dark,q) || j<=1 && (light.Road.Contains(q) || dark.Road.Contains(q)))
                {ok=false;break;}
            }
            if(!ok)continue;
            // The landing needs a direct, dry way back to the clearing.
            ok=DiscoveryTrail(at,hub).All(q=>q!=at && Safe(light,q) && Safe(dark,q));
            if(ok)possible.Add((at,Math.Abs(d-8)*13+((at.X*37+at.Y*17+light.Seed)&31)));
        }
        if(possible.Count>0)return possible.MinBy(v=>v.score).p;
        // Choose the quiet side of the protected clearing in both worlds.
        // A whirlpool senses approach, so keep its radius off the through road.
        var h=light.Hubs[n];
        return (from dx in new[]{-3,3,-2,2,0} from dy in new[]{-3,-2}
            let p=new PixelPoint(h.X+dx,h.Y+dy)
            where !(from x in Enumerable.Range(p.X-1,3) from y in Enumerable.Range(p.Y-1,3)
                where light.Water.Contains(new(x,y)) || dark.Water.Contains(new(x,y)) ||
                    light.Rise[y,x]>0 || dark.Rise[y,x]>0 select 1).Any()
            orderby (from x in Enumerable.Range(p.X-1,3) from y in Enumerable.Range(p.Y-1,3)
                where light.Road.Contains(new(x,y)) || dark.Road.Contains(new(x,y)) select 1).Count()
            select p).First();
    }

    private static void PairFields(EventBook book,DecorBook decor,BookMap light,BookMap dark,PixelPoint day,PixelPoint night)
    {
        int Place(BookMap from,BookMap to,PixelPoint pos,PixelPoint target,string title)
        {
            var e=new ScriptEvent{Id=book.NewEventId(),Name=title+" · "+to.Name,Map=EventBook.FieldKey(from.Id),X=pos.X,Y=pos.Y};
            var page=e.Pages[0];
            page.Priority=EventPriority.Below;
            page.Trigger=EventTrigger.Touch;
            page.Sprite=(int)SpriteId.Whirlpool;
            page.Commands.Add(new EventCommand("transfer",null,3,to.Id,target.X,target.Y+3,2,1));
            book.Events.Add(e);
            return e.Id;
        }
        int there=Place(light,dark,day,night,"Dark World");
        int back=Place(dark,light,night,day,"Light World");
        (decor.WorldPairs??=new()).Add(new(light.Id,dark.Id,there,back));
    }

    // Older private builds saved a misdecoded separator. Only write the canonical form.
    private static bool GeneratedLabel(string name,string prefix)=>
        name!=null && (name.StartsWith(prefix+" \u00b7 ",StringComparison.Ordinal) ||
                       name.StartsWith(prefix+" \u00c2\u00b7 ",StringComparison.Ordinal));

    internal int OppositeField(int id)
    {
        var pair=_decor.WorldPairs?.Find(p=>p.Light==id || p.Dark==id);
        if(pair==null)return 0;
        int target=pair.Light==id?pair.Dark:pair.Light;
        return _project.Map(target)!=null?target:0;
    }

    // Reserve the walk up to a portal as well as the arrival. An event tile
    // alone would still allow a new roof or foundation between the two.
    private void ReservePortalAccess(int id,HashSet<PixelPoint> blocked)
    {
        var pair=_decor.WorldPairs?.Find(p=>p.Light==id || p.Dark==id);
        if(pair==null)return;
        int local=pair.Light==id?pair.Outbound:pair.Return;
        int remote=pair.Light==id?pair.Return:pair.Outbound;
        foreach(var e in _book.Events)
        {
            if(e.Id==local && e.Map==EventBook.FieldKey(id))
                for(int j=-1;j<=3;j++)for(int i=-1;i<=1;i++)blocked.Add(new(e.X+i,e.Y+j));
            if(e.Id!=remote)continue;
            foreach(var c in e.Pages.SelectMany(p=>p.Commands))
                if(c.Op=="transfer" && c.Arg(0)==3 && c.Arg(1)==id)
                    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)blocked.Add(new(c.Arg(2)+i,c.Arg(3)+j));
        }
    }

    private void DropWorldPairs(List<int> ids)
    {
        if(_decor.WorldPairs==null)return;
        foreach(var pair in _decor.WorldPairs.Where(p=>ids.Contains(p.Dark) || ids.Contains(p.Light)).ToArray())
        {
            // Only remove the generated return event. Leave replacement scripts intact.
            _book.Events.RemoveAll(e=>(e.Id==pair.Outbound && e.Map==EventBook.FieldKey(pair.Light) ||
                e.Id==pair.Return && e.Map==EventBook.FieldKey(pair.Dark)) && e.Pages.Count==1 &&
                e.Pages[0].Commands.Count==1 && e.Pages[0].Commands[0] is {Op:"transfer"} cmd &&
                cmd.Arg(0)==3 && ids.Contains(cmd.Arg(1)));
            _decor.WorldPairs.Remove(pair);
        }
        if(_decor.WorldPairs.Count==0)_decor.WorldPairs=null;
    }

    private async Task PairMaps(int[] ids,bool fresh=false)
    {
        if(_painting || _picking || WorldDialog!=null || Shapes!=null || ids.Length==0)return;
        if(!fresh && await Dialogs.Ask(this,"Generate Dark World",
            $"Make a Dark World map for each of the {ids.Length} outside map(s) that have none yet? Portals join them. Rooms and events stay as they are. One Undo takes all the new maps away.",
            "Generate","Cancel")!=0)return;
        var status=new TextBlock{Text="Looking for clearings...",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(20)};
        var progress=new Window{Title="GD Editor  ·  Dark World",ShowInTaskbar=false,Width=480,Height=142,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=status,CanResize=false};
        bool busy=true;
        progress.Closing+=(_,e)=>{if(busy)e.Cancel=true;};
        string error=null;
        var modal=progress.ShowDialog(this);
        try
        {
            if((_open?.Kind!=MapKind.Field || fresh) && Find(Maps,MapKind.Field,ids[0]) is {} first)await Open(first);
            await MakeDarkFields(ids,t=>status.Text=t,fresh);
        }
        catch(Exception ex){error=ex.Message;}
        finally {busy=false;progress.Close();await modal;}
        if(error!=null)await Dialogs.Ask(this,"Dark World",error,"Close");
    }

    // Older fields have no continental seed. Reconstruct a height guide from
    // saved water, paths, buildings and hills, leaving their original scripts alone.
    private Continent ReadField(BookMap map,PixelPoint p)
    {
        int w=map.Width,h=map.Height;
        var a=new Continent(1,1,unchecked(42737+map.Id*39581+w*183+h*17),w,h);
        var marks=_decor.Depth.GetValueOrDefault($"{FieldKey(map.Id)}/0/{w}/{h}");
        var tiles=_work.GetValueOrDefault(FieldKey(map.Id))??LoadTiles(FieldKey(map.Id));
        a.Hubs[0]=new(Math.Clamp(p.X,5,w-6),Math.Clamp(p.Y+2,5,h-6));
        foreach(var q in a.Cells(0))
        {
            int x=q.X,y=q.Y;
            var m=marks?.GetValueOrDefault(y<<16|x);
            if(m?.Tile!=tiles[y,x])m=null;
            bool water=m?.Terrain is "auto:lake" or "dark:pool" || tiles[y,x] is 717 or 726 or 740;
            if(m?.Terrain=="auto:path")a.Road.Add(q);
            a.Soil[y,x]=m?.Design!=null?13:m?.Biome??0;
            a.Rise[y,x]=m?.Rise??0;
            a.HeightMap[y,x]=water?-.34:m?.Design!=null?.65:.23+.18*a.Rise[y,x];
        }
        if(w*h>18000)
        {
            // Sample the outlines of large source features. Thousands of isolated
            // wet tiles would otherwise spend the entire sheet on unique foam.
            int radius=(int)Math.Ceiling(w*h/5200.0);
            var sums=new double[h+1,w+1];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                sums[y+1,x+1]=a.HeightMap[y,x]+sums[y,x+1]+sums[y+1,x]-sums[y,x];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int left=Math.Max(0,x-radius),right=Math.Min(w,x+radius+1);
                int top=Math.Max(0,y-radius),bottom=Math.Min(h,y+radius+1);
                a.HeightMap[y,x]=(sums[bottom,right]-sums[bottom,left]-sums[top,right]+sums[top,left])/((right-left)*(bottom-top));
                a.Rise[y,x]=a.HeightMap[y,x]>.49?2:a.HeightMap[y,x]>.34?1:0;
                a.Soil[y,x]=0;
            }
        }
        return a;
    }

    private static (int From,int To,ScriptEvent E,EventCommand C)[] TwinRoads(EventBook book,Dictionary<int,Continent> seeds)
    {
        // Copy only ordinary two-way roads made by the world generator. Never
        // duplicate a story command or route an old entrance into another world.
        var routes=new List<(int From,int To,ScriptEvent E,EventCommand C)>();
        foreach(var (id,land) in seeds)
        foreach(var e in book.Events.Where(v=>v.Map==EventBook.FieldKey(id) && GeneratedLabel(v.Name,"Road")))
        {
            if(e.Pages.Count!=1 || e.Pages[0].Trigger!=EventTrigger.Touch || e.Pages[0].Commands.Count!=1)continue;
            var c=e.Pages[0].Commands[0];
            if(c.Op!="transfer" || c.Arg(0)!=3 || !seeds.TryGetValue(c.Arg(1),out var next) ||
               (uint)e.X>=land.Width || (uint)e.Y>=land.Height || (uint)c.Arg(2)>=next.Width || (uint)c.Arg(3)>=next.Height)continue;
            routes.Add((id,c.Arg(1),e,c));
        }
        return routes.Where(r=>r.From!=r.To && routes.Any(t=>t.To==r.From && t.From==r.To))
            .DistinctBy(r=>(r.From,r.E.X,r.E.Y,r.To,r.C.Arg(2),r.C.Arg(3))).ToArray();
    }

    private static void AddTwinRoads(IEnumerable<(int From,int To,ScriptEvent E,EventCommand C)> roads,
        EventBook book,Dictionary<int,BookMap> made)
    {
        foreach(var r in roads)
        {
            var exit=new ScriptEvent{Id=book.NewEventId(),Map=EventBook.FieldKey(made[r.From].Id),
                Name="Road · "+made[r.To].Name,X=r.E.X,Y=r.E.Y};
            exit.Pages[0].Priority=EventPriority.Below;
            exit.Pages[0].Trigger=EventTrigger.Touch;
            exit.Pages[0].Commands.Add(new EventCommand("transfer",null,3,made[r.To].Id,r.C.Arg(2),r.C.Arg(3),r.C.Arg(4),1));
            book.Events.Add(exit);
        }
    }

    internal async Task<int> MakeDarkFields(int[] ids,Action<string> progress=null,bool fresh=false)
    {
        if(_worldBroken || _bookBroken || _open?.Kind!=MapKind.Field || _openPicture==null)
            throw new InvalidOperationException("Open an outside map of your own first.");
        var pending=ids.Distinct().Where(id=>OppositeField(id)==0 && _project.Map(id)!=null).ToArray();
        if(pending.Length==0)return 0;
        var world=WorldBook.FromJson(WorldJson());
        var book=EventBook.FromJson(_book.ToJson());
        var decor=DecorBook.FromJson(_decor.ToJson());
        var seeds=new Dictionary<int,Continent>();
        var gates=new Dictionary<int,PixelPoint>();
        var missing=new List<string>();
        foreach(int id in pending)
        {
            var field=world.Map(id);
            var site=GateSite(Find(Maps,MapKind.Field,id),false);
            if(site.Suggested is not {} spot){missing.Add(field.Name);continue;}
            gates[id]=spot;
            seeds[id]=ReadField(field,spot);
        }
        if(seeds.Count==0)throw new InvalidOperationException("No safe portal site. Leave a clear 3 x 5 patch of walkable ground away from events and the start, then try again.");
        var roads=TwinRoads(book,seeds);
        foreach(var r in roads)
        {
            seeds[r.From].Outlets.Add(new(r.E.X,r.E.Y));
            seeds[r.To].Outlets.Add(new(r.C.Arg(2),r.C.Arg(3)));
        }
        var folder=world.AddFolder(NewName((pending.Length==1?world.Map(pending[0]).Name+" · ":"")+"Dark World",world.Folders.Select(f=>f.Name)),0);
        world.Tilesets??=new();
        int set=world.Tilesets.Select(t=>t.Id).DefaultIfEmpty().Max()+1;
        var sources=new Dictionary<int,string>();
        var made=new Dictionary<int,BookMap>();
        var interiors=new List<WorldBatch>();
        foreach(var (id,source) in seeds)
        {
            var field=world.Map(id);
            var canvas=new ShapeWindow(this,studio:true,continent:source);
            try
            {
                var dark=canvas.PlanNight(source);
                await canvas.DrawContinent(dark,58,t=>progress?.Invoke($"{made.Count+1} / {seeds.Count}  ·  {field.Name}\n{t}"));
                var twin=world.AddMap(field.Name+" · Dark",folder.Id,field.Width,field.Height,NightLook,52);
                made.Add(id,twin);
                var hub=dark.Hubs[0];
                var portal=new PixelPoint(hub.X,hub.Y-2);
                canvas.PortalSeal(portal,true);
                sources[set]=WriteRegion(dark,0,canvas,twin,world,decor,set);
                set++;
                PairFields(book,decor,field,twin,gates[id],portal);
            }
            finally {canvas.CanvasMap.Bitmap?.Dispose();canvas.Close();}
        }
        AddTwinRoads(roads,book,made);
        var open=fresh?world.Map(pending[0]):made.Values.First();
        var results=await CommitGeneratedWorld("Dark World",world,book,decor,sources,interiors,progress);
        _treeOpen.Add("own:"+open.Folder);
        FieldsInTree();
        if(Find(Maps,MapKind.Field,open.Id) is {} node){await Open(node);ShowInTree(node);}
        _state.Text=$"{made.Count} Dark World map(s) created. "+results+"Right-click a map to open its other world."+
            (missing.Count==0?"":"  No room for a portal on "+string.Join(", ",missing)+".");
        return made.Count;
    }

    internal sealed partial class ShapeWindow
    {
        internal Continent PlanNight(Continent light)=>PlanContinent(light.Columns,light.Rows,
            light.Seed^0x576b1,50,light.ExtraRoads,light);

        // The native whirlpool picture is also used by caves. Give only the
        // world crossing a broken stone ring with four destination-coloured gems.
        // Ink the existing ground so the aperture remains an ordinary walkable tile.
        internal void PortalSeal(PixelPoint p,bool dark)
        {
            uint outer=Gem(0x201828),low=Gem(0x382840),rim=Gem(0x705070),stone=Gem(0x987890),lit=Gem(0xd0b0a0);
            uint facet=Gem(dark?0xc87818u:0x983070u),jewel=Gem(dark?0xffc038u:0xff68b8u),tip=Gem(dark?0xfff8a8u:0xffd0f0u);
            for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
            {
                var q=new PixelPoint(p.X+i,p.Y+j);
                if(!Output.TryGetValue(q,out var m) || m.Terrain is not ("wild:soil" or "auto:path"))continue;
                var tile=(uint[])GroundPixels(m.Tile).Clone();
                for(int k=0;k<256;k++)
                {
                    int x=16*i+k%16-5,y=16*j+k/16-8;
                    int u=Math.Abs(x),v=Math.Abs(y),r=u*u+v*v;
                    int axis=Math.Min(u,v),along=Math.Max(u,v);
                    bool joint=axis<=1 || Math.Abs(u-v)<=1;
                    uint c=tile[k];
                    if(r<=225)c=Tint(c,low,r<90?60:35);
                    if(x*x+(y-2)*(y-2)<=289 && r>=144)c=Tint(c,outer,70);
                    if(r>=105 && r<=265 && !joint)
                        c=r<126 || r>231?outer:r<147?low:r>199?y<0?lit:rim:y<0?stone:rim;
                    if(Math.Abs(u-v)<=1 && r>=138 && r<=210)c=axis==9?tip:facet;
                    int gem=Math.Abs(along-15)+axis;
                    if(gem<=5)c=gem==5?outer:gem==4?lit:gem==3?low:gem==2?facet:y<0 || gem==0?tip:jewel;
                    tile[k]=c;
                }
                Output[q]=m with{Tile=Variant(tile)};
            }
        }

        // A whole stamp either fits the region, clear of the paths and gate,
        // or is skipped. Stems are solid, bright canopies draw above the player.
        private void PopulateTwilight(Continent a,int n,int density)
        {
            if(density<=0)return;
            var free=a.Cells(n).Where(p=>WorldPlantSite(p) && !a.Reserve.Contains(p) && !_sparseWorld.Contains(p) && !_poolMargin.Contains(p)).ToHashSet();
            var roots=new HashSet<PixelPoint>();
            var buffer=new HashSet<PixelPoint>();
            double detail=a.Geography.Detail/100d;
            double scale=6.0*(a.Geography.Clusters/100d);
            bool Nearby(PixelPoint p)=>roots.Contains(p);
            void Claim(PixelPoint p)
            {
                int gap=1+a.Geography.Spacing/35;
                for(int j=-gap;j<=gap;j++)for(int i=-gap;i<=gap;i++)roots.Add(new(p.X+i,p.Y+j));
            }
            foreach(var p in free.OrderBy(p=>Noise(p.X,p.Y,848)).ToArray())
            {
                if(!free.Contains(p))continue;
                int kind=Output[p].Biome;
                bool tree=kind==10 || kind==12 && Noise(p.X,p.Y,849)<2600 ||
                    ClassicDark && kind==14 && Noise(p.X,p.Y,849)<5400 ||
                    Output[p].Rise>0 && (a.Forest.Contains(p) || kind is 11 or 14 && Noise(p.X,p.Y,849)<3000);
                bool cap=!tree && !ClassicDark && kind==14 && Noise(p.X,p.Y,3096)<5200;
                if((tree || cap) && Clearing(a,p,scale))continue;
                bool young=(tree || cap) && YoungTree(a,p);
                int w=cap?(young?2:3):young?3:tree?4:2,h=cap || young?3:tree?5:2;
                int rate=tree && a.Forest.Contains(p)?220:tree?90:cap?65:kind==14?13:kind==11?9:4;
                double grove=Region(p.X/scale,p.Y/scale,1851);
                double cluster=1+detail*(a.Geography.Clumping/65d)*(Math.Clamp((grove-.31)*6,0,2.6)-1);
                if(Noise(p.X,p.Y,850)>=cluster*rate*density*((tree || cap?a.Geography.Trees:a.Geography.Rocks)/100d)*(.3+Region(p.X/scale,p.Y/scale,851)))continue;
                int v=Noise(p.X,p.Y,852)%6;
                int stem=cap && young?v%2:tree || cap?1:0;
                var foot=new PixelPoint(p.X+stem,p.Y+h-1);
                if(Nearby(foot) || !young && !cap && Nearby(new(foot.X+1,foot.Y)))continue;
                bool fits=true;
                for(int j=0;j<h && fits;j++)for(int i=0;i<w;i++)
                    if((tree || cap) && buffer.Contains(new(p.X+i,p.Y+j)) || !free.Contains(new(p.X+i,p.Y+j)) ||
                        Output[new(p.X+i,p.Y+j)].Rise!=Output[p].Rise){fits=false;break;}
                if(!fits)continue;
                if(tree && WorldStand(a,p,kind==12?10:8,young,free,buffer,Nearby,Claim))continue;
                if(tree || cap)SpaceTrees(buffer,p,w,h,a.Geography.TreeGap);
                var art=cap?Mushroom(w,v%4):young?Sapling(kind==12?10:8,v%4):tree?null:ClassicDark?ClassicBoulder(2):Formation(w,v);
                string stamp=Guid.NewGuid().ToString("N");
                for(int j=0;j<h;j++)for(int i=0;i<w;i++)
                {
                    var q=new PixelPoint(p.X+i,p.Y+j);
                    free.Remove(q);
                    var piece=new uint[256];
                    for(int k=0;k<256;k++)
                        if(tree && !young)
                        {
                            uint c=_regionTiles[28+j*4+i][k];
                            piece[k]=DarkTreeInk(c,v);
                        }
                        else piece[k]=art[(j*16+k/16)*16*w+i*16+k%16];
                    if(!piece.Any(c=>c!=0))continue;
                    var m=Output[q];
                    bool solid=cap || young?j==2 && i==stem:j==h-1 && (!tree || i is 1 or 2);
                    if(solid)Claim(q);
                    Output[q]=m with {Terrain="wild:tree",Stamp=stamp,Foot=p.Y+h,Under=m.Tile,Plant=cap?Cap:tree?23:ClassicDark?0:19,
                        Tile=solid?Variant(GroundPixels(m.Tile),1):m.Tile,Crown=Variant(piece)};
                }
            }
            foreach(var p in free)
            {
                var m=Output[p];
                int chance=m.Biome switch{10=>28,12=>32,14=>20,_=>12};
                int v=Noise(p.X,p.Y,855)%6;
                bool solid=m.Rise==0 && Noise(p.X,p.Y,856)<2400 && !Nearby(p);
                int plant=solid?(m.Biome is 10 or 12?Bramble:Flint):21+v%2;
                int power=plant==Flint?a.Geography.Rocks:a.Geography.Plants;
                double bed=Region(p.X/4.3,p.Y/4.3,1852);
                double pattern=m.Rise>0?1:1+a.Geography.Clumping/100d*(Math.Clamp((bed-.28)*6,0,3)-1);
                pattern*=HabitatRate(a,p,plant);
                if(Noise(p.X,p.Y,853)>=pattern*chance*density*(power/100d)*(.16+Region(p.X/5.5,p.Y/5.5,854)))continue;
                var art=solid?RegionalProp(m.Biome==10?8:m.Biome==12?10:9,plant,v):SpectralFlower(plant,v);
                if(ClassicDark && !solid)plant=plant==21?5:6;
                if(m.Rise>0){Output[p]=m with{Plant=plant,Detail=Variant(art)};continue;}
                if(solid)Claim(p);
                Output[p]=m with {Terrain="wild:plant",Plant=plant,Under=m.Tile,
                    Tile=m.Tile,Detail=Variant(art)};
            }
        }
    }
}
