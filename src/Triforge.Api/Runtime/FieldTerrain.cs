using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Triforge.Api;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

// Optional editor marks. A stamp is valid only while the corresponding map
// cell still contains its tile. A hand-edited upper always takes precedence.
internal sealed partial class FieldTerrain
{
    internal const int MaxHillLevel = 7;
    internal sealed record Mark(int Tile,int Foot,string Terrain,string Stamp,int Under=-1,
        int Crown=-1,int Detail=-1,int Bank=0,int Surface=-1,int Rise=0,int Plant=0,Passage Crossing=null,BookWaterfall Cascade=null,byte[] TreeDepth=null,int Biome=0,Building Design=null,bool Trail=false);
    // A read-only subset of the editor's existing structure metadata.
    internal sealed record Building(int Kind,int Floors,int Door,int Depth);
    internal sealed class Book
    {
        public Dictionary<string,Dictionary<int,Mark>> Depth {get;set;}
        public List<Pair> WorldPairs {get;set;}
        public sealed record Pair(int Light,int Dark);
    }
    private sealed record Standing(int X,int Y,int Base,ModImage Image);
    private sealed record Wave(int X,int Y,ModImage Image);
    private readonly List<Standing> _props=new();
    private readonly List<Wave> _waves=new();
    // Attach only to the sprite created at this exact cell. Its lifetime
    // is owned by the game, so a later use of the slot gets its own look.
    private sealed class Carried(ModImage image) : ILook
    {
        public void Draw(Actor actor,int priority)
        {
            Game.Graphics.DrawPieces(LookRunner.Pieces,p=>
                p.Size==16 && p.Char is 0x42 or 0x44 or 0x46 ? image :
                Game.Graphics.SpriteChars(p.Char,p.Size,p.Attr>>1&7));
        }
    }
    private sealed record Liftable(int X,int Y,int Native,ModImage Frames,ModImage Art)
    {
        internal bool Present=true;
        internal bool Broken,Flat;
        internal void Lift()
        {
            // The first lift frame already moves the sprite toward the
            // hands. Match its age and kind as well as the source cell.
            for(int slot=15;slot>=0;slot--)
            {
                if(sprite_type[slot]!=0xec || sprite_state[slot]!=10 || sprite_delay_main[slot]<14 ||
                    sprite_C[slot]!=(Native==527?1:2) ||
                    ActorTable.At(slot) is not {} item || item.ActiveLook!=null ||
                    Math.Abs(item.X-X*16)>20 || Math.Abs(item.Y-Y*16)>24)continue;
                item.Look=new Carried(Art);
                return;
            }
        }
    }
    private readonly Dictionary<(int,int),Liftable> _liftables=new();
    private int _phase=-1;
    private static readonly Dictionary<ModWorld,FieldTerrain> Fields=new();

    internal static Book Read(string folder)
    {
        string path=Path.Combine(folder,"zelda3_objects.json");
        if(!File.Exists(path))return null;
        try { return JsonSerializer.Deserialize<Book>(File.ReadAllText(path)); }
        catch(Exception e) { Game.Log.Error("Terrain","Could not read field marks. "+e.Message);return null; }
    }

    internal static void Attach(Book book,BookMap m,ModWorld world,OwnTiles own,List<int> solid)
    {
        if(book?.Depth==null)return;
        string key=$"{0x100000+m.Id}/0/{m.Width}/{m.Height}";
        book.Depth.TryGetValue(key,out var marks);
        book.Depth.TryGetValue($"{0x100000+m.Id}/1/{m.Width}/{m.Height}",out var foreground);
        if(marks==null && foreground==null)return;
        marks??=new();
        int[] lower=m.GetTiles(),upper=BookUpper.Decode(m.Upper,lower.Length);
        var field=new FieldTerrain();
        var animated=new Dictionary<(int,int,int,int),ModImage>();
        ModImage Motion(uint[] px,int tile,int kind,int x,int y)
        {
            var key=(tile,kind,x&7,y&7);
            if(!animated.TryGetValue(key,out var sequence))
                animated[key]=sequence=new ModImage(16,16*ShoreMotion.Frames,SpectralMotion.Strip(px,kind,x,y),16,16);
            return sequence;
        }
        var graphics=Game.Graphics;
        var tiles=Game.World.Tiles;
        var area=(AreaId)(m.Look&127);
        var groups=new Dictionary<string,List<(int x,int y,Mark mark)>>();
        bool Custom(int id)=>id>=BookMap.OwnBase && own.Has(id);
        // World generation makes a solid copy of the floor so the editor can
        // route around the plant. Use the original floor to validate that copy
        // before replacing its collision with a native, removable object.
        bool PlantFloor(Mark mark)
        {
            if(mark.Tile!=mark.Under && own.TypeOf(mark.Tile)!=1)return false;
            if(Custom(mark.Under))return own.TypeOf(mark.Under) is 0 or 4;
            // 0x48 and 0x4a are the game's walkable ground after a cut or lift.
            return mark.Under>=0 && mark.Under<Game.World.Overworld.Map16Count &&
                Game.World.Overworld.Map16Behaviors(mark.Under).All(t=>t is 0 or 4 or 0x48 or 0x4a);
        }
        uint[] ReadTile(int id)
        {
            if(id<BookMap.OwnBase || !own.Find(id,out var sheet,out int frame,out _))return null;
            sheet.FrameOrigin(frame,out int sx,out int sy);
            uint[] px=new uint[256];
            for(int i=0;i<256;i++)px[i]=sheet.GetPixel(sx+i%16,sy+i/16);
            return px;
        }
        // A stamped tree can occupy the editor's upper cell while its bank
        // or cliff is still referenced by the lower mark. Restore that
        // picture first and render the stamp separately at its own depth.
        int raised=0;
        if(foreground!=null)
        {
            var blank=new ModImage(16,16,new uint[256]);
            foreach(var (pos,prop) in foreground)
            {
                int x=pos&65535,y=pos>>16,idx=y*m.Width+x;
                if((uint)x>=m.Width || (uint)y>=m.Height || prop?.Stamp==null || prop.Foot<=0 ||
                    prop.Foot>m.Height+32 || prop.Tile!=upper[idx] || !FieldArt.Scenery(prop.Tile))continue;
                raised++;
                int restore=-1;
                if(marks.TryGetValue(pos,out var ground) && ground?.Tile==lower[idx])
                    restore=ground.Detail>=0?ground.Detail:ground.Crown;
                upper[idx]=restore;
                tiles.SetPicture(world,x*16,y*16,blank,0,TileLayer.Upper);
                string id="upper/"+prop.Stamp;
                if(!groups.TryGetValue(id,out var parts))groups[id]=parts=new();
                parts.Add((x,y,prop));
            }
        }
        var covered=field.AttachCrossings(marks,m,lower,upper,world,own,solid);
        foreach(var (pos,mark) in marks)
        {
            int x=pos&65535,y=pos>>16,idx=y*m.Width+x;
            if(mark==null || (uint)x>=m.Width || (uint)y>=m.Height || lower[idx]!=mark.Tile)continue;
            int up=upper[idx];
            bool waterfall=mark.Cascade!=null && up==mark.Cascade.Art;
            bool owns=up>=0 && (waterfall || up==mark.Detail || up==mark.Crown) && Custom(up) && solid?.Contains(up)!=true;
            if(mark.Stamp!=null && (mark.Foot>0 || (owns && Custom(mark.Crown))))
            {
                if(!groups.TryGetValue(mark.Stamp,out var parts))groups[mark.Stamp]=parts=new();
                parts.Add((x,y,mark));
            }
            bool shore=mark.Terrain=="auto:lake" && mark.Bank>=0;
            int glow=SpectralMotion.Kind(mark.Terrain,mark.Plant);
            // Hills are baked into the lower tile. A plant or a tree can own
            // the upper image without changing the ledge under its canopy.
            bool hill=mark.Rise is >=1 and <=MaxHillLevel && Custom(mark.Tile) &&
                solid?.Contains(mark.Tile)!=true && (up<0 || solid?.Contains(up)!=true) &&
                !(mark.Terrain is "wild:tree" or "wild:plant" && mark.Tile!=mark.Under);
            if(hill || owns && (shore || mark.Terrain=="auto:cliff" || glow is SpectralMotion.Pool or SpectralMotion.Lava))
            {
                // The engine queries this same 8px grid for player, sprites
                // and projectiles. Untagged maps retain their native rules.
                if(mark.Surface>=0)
                    for(int q=0;q<4;q++)
                    {
                        int type=mark.Surface>>(q*4)&15;
                        if(type is 0 or 1 or 8 or 9)
                            tiles.SetOutdoors(world,x*16+(q&1)*8,y*16+(q>>1)*8,(TileBehavior)type);
                    }
            }
            if(!owns || covered.Contains(pos))continue;
            uint[] art=ReadTile(up);
            // The crown is independently Y-sorted below. Leave the ground
            // visible through all transparent parts of the detail.
            if(Custom(mark.Crown) && mark.Stamp!=null)
            {
                var leaves=ReadTile(mark.Crown);
                for(int i=0;i<256;i++)if(leaves[i]!=0 && leaves[i]==art[i])art[i]=0;
            }
            var picture=new ModImage(16,16,art);
            tiles.SetPicture(world,x*16,y*16,picture,0,TileLayer.Upper);
            if(mark.Terrain=="wild:plant" && mark.Plant is 4 or 9 or 26 or 27 && up==mark.Detail &&
                mark.Stamp==null && mark.Surface<=0 && mark.Crossing==null && mark.Cascade==null && PlantFloor(mark))
            {
                // Let the game's normal map16 lift, glove check, sword cut,
                // drops and memory decide exactly when this object is gone.
                int native=mark.Plant is 9 or 26?527:54;
                world.SetTile(0,x,y,native);
                tiles.SetOutdoors(world,x*16,y*16,2,2,null);
                if(!Custom(mark.Under))
                    tiles.SetPicture(world,x*16,y*16,new ModImage(16,16,graphics.TilePixels(area,mark.Under,false)));
                else if(mark.Under!=mark.Tile && own.Find(mark.Under,out var floor,out int at,out _))
                    tiles.SetPicture(world,x*16,y*16,floor,at);
                var frames=new uint[512];art.CopyTo(frames,0);
                field._liftables[(x,y)]=new(x,y,native,new ModImage(16,32,frames,16,16),picture){Flat=mark.Rise==0};
            }
            else if(waterfall)
            {
                var strip=WaterfallMotion.Strip(mark.Cascade,x,y,ReadTile(mark.Cascade.Previous),mark.Terrain);
                field._waves.Add(new(x*16,y*16,new ModImage(16,16*ShoreMotion.Frames,strip,16,16)));
            }
            else if(glow is SpectralMotion.Pool or SpectralMotion.Lava or SpectralMotion.Pink or SpectralMotion.Blue or SpectralMotion.Seam)
                field._waves.Add(new(x*16,y*16,Motion(art,up,glow,x,y)));
            else if(shore && art.Any(ShoreMotion.Wet))
            {
                var strip=new uint[256*ShoreMotion.Frames];
                for(int f=0;f<ShoreMotion.Frames;f++)
                    for(int i=0;i<256;i++)
                        strip[256*f+i]=ShoreMotion.Water(art[i],16*x+i%16,16*y+i/16,f);
                field._waves.Add(new(x*16,y*16,new ModImage(16,16*ShoreMotion.Frames,strip,16,16)));
            }
        }
        // The four-wide grove tree has two broad canopy rows, a narrow
        // trunk and transparent padding below its base in the source stamp.
        int green=graphics.Colors(area)[38]&32767;
        uint[][] skullArt=null;bool skullLook=FieldArt.SkullTreeLook(graphics,(int)area);
        foreach(var (keyName,group) in groups)
        {
            bool top=keyName.StartsWith("upper/",StringComparison.Ordinal);
            int foot=group.Max(a=>a.mark.Foot);
            if(foot<=0 || foot>m.Height+32)continue;
            int left=group.Min(a=>a.x),right=group.Max(a=>a.x);
            bool skull=skullLook && group.Count==20 && right-left==3 && group.All(a=>FieldArt.SkullTreeIndex(a.mark.Tile)>=0) && group.Select(a=>a.mark.Tile).Distinct().Count()==20;
            bool tree=skull || right-left==3 && group.Count>=8 &&
                (group.Any(a=>a.mark.Crown>=0) || group.Any(a=>a.mark.Tile==174) && group.Any(a=>a.mark.Tile is 78 or 79 or 28 or 29));
            if(!top && !tree && !group.Any(a=>a.mark.Terrain=="wild:tree") && (group.Count<2 || group.All(a=>a.y==group[0].y)))continue;
            bool wild=group.Any(a=>a.mark.Terrain=="wild:tree");
            int bottom=wild?group.Where(a=>a.mark.Terrain=="wild:tree" && a.mark.Tile!=a.mark.Under)
                .Select(a=>(a.y+1)*16).DefaultIfEmpty(foot*16).Max():
                skull?foot*16:tree?(foot-1)*16:Math.Min(foot,group.Max(a=>a.y)+1)*16;
            foreach(var (x,y,mark) in group)
            {
                bool lifted=mark.Crown>=0;
                uint[] px;
                if(lifted)px=ReadTile(mark.Crown);
                else if(skull)px=(skullArt??=FieldArt.SkullTreeSilhouette(graphics,(int)area))[FieldArt.SkullTreeIndex(mark.Tile)];
                else if(Custom(mark.Tile))px=ReadTile(mark.Tile);
                else if(mark.Tile>=0 && mark.Tile<4096)
                    px=(uint[])graphics.TilePixels(area,mark.Tile,true).Clone();
                else continue;
                if(px==null)continue;
                if(!lifted && !Custom(mark.Tile) && !skull)
                {
                    for(int i=0;i<256;i++)
                    {
                        uint c=px[i];
                        if(((c>>3&31)|(c>>6&992)|(c>>9&31744))==green)px[i]=0;
                    }
                }
                if(tree && !lifted && solid?.Contains(mark.Tile)!=true &&
                    !(upper[y*m.Width+x]>=0 && solid?.Contains(upper[y*m.Width+x])==true))
                {
                    for(int sy=0;sy<2;sy++)for(int sx=0;sx<2;sx++)
                    {
                        int cx=x*16+sx*8+4,cy=y*16+sy*8+4;
                        bool trunk=Math.Abs(cx-(left*16+32))<=12 && cy>=bottom-16 && cy<bottom;
                        if(trunk || !top)tiles.SetOutdoors(world,cx,cy,trunk?TileBehavior.Solid:TileBehavior.Floor);
                    }
                }
                if(top && !tree && mark.Tile is 54 or 527 or 877 or 878 or 884 or 885)
                    tiles.SetOutdoors(world,x*16,y*16,2,2,TileBehavior.Solid);
                if(px.Any(c=>c!=0))
                {
                    if(lifted && mark.TreeDepth!=null)
                    {
                        foreach(var (baseY,layer) in CrownLayers(px,mark.TreeDepth,y,m.Height,bottom))
                            field._props.Add(new(x*16,y*16,baseY,new ModImage(16,16,layer)));
                        continue;
                    }
                    var sprite=lifted && SpectralMotion.Kind(mark.Terrain,mark.Plant)==SpectralMotion.Crystal
                        ?Motion(px,mark.Crown,SpectralMotion.Crystal,x,y):new ModImage(16,16,px);
                    field._props.Add(new(x*16,y*16,bottom,sprite));
                }
            }
        }
        Fields[world]=field;
        Game.Log.Write("Terrain",$"Field {m.Id}, {field._props.Count} standing cells, {field._waves.Count} animated banks, {raised} separated upper cells");
    }

    // Diagnostic pixel readback for editor/engine parity tests.
    internal static uint[] StandingPixels(ModWorld world,int x,int y)
    {
        if(!Fields.TryGetValue(world,out var field))return null;
        var prop=field._props.FirstOrDefault(p=>p.X==x*16 && p.Y==y*16);
        if(prop==null)return null;
        var pixels=new uint[256];
        for(int k=0;k<256;k++)pixels[k]=prop.Image.GetPixel(k%16,k/16);
        return pixels;
    }

    // Offsets are relative to the tile, so moving the stamp moves its
    // depth too. A single byte covers all but the actual overlaps.
    internal static IEnumerable<(int baseY,uint[] layer)> CrownLayers(uint[] pixels,byte[] offsets,int y,int height,int fallback)
    {
        if(offsets?.Length is not (1 or 256) || offsets.Any(d=>d>7 || y+d>height))
        {
            yield return (fallback,pixels);
            yield break;
        }
        if(offsets.Length==1)
        {
            yield return ((y+offsets[0])*16,pixels);
            yield break;
        }
        var layers=new uint[8][];
        for(int i=0;i<256;i++)
            if(pixels[i]!=0)(layers[offsets[i]]??=new uint[256])[i]=pixels[i];
        for(int d=0;d<layers.Length;d++)
            if(layers[d]!=null)yield return ((y+d)*16,layers[d]);
    }

    internal static bool Active => Fields.Count!=0 && !Game.World.IsIndoors &&
        ModWorldRegistry.Instance.Current is {} world && Fields.ContainsKey(world);

    // Event routes move X/Y directly. The native sprite probe uses velocity
    // and can miss a step entirely. Check all four corners of the foot box.
    internal static bool PlantAt(ModWorld world,int x,int y)=>world!=null &&
        Fields.TryGetValue(world,out var field) && field._liftables.TryGetValue((x,y),out var plant) && plant.Present;

    internal static bool BlocksFeet(int x,int y)
    {
        var world=ModWorldRegistry.Instance.Current;
        if(x<0 || y<0 || x+16>world.PixelWidth(0) || y+16>world.PixelHeight(0))return true;
        bool Stops(int i,int j)=>Fields.TryGetValue(world,out var field) &&
            field._liftables.TryGetValue((i>>4,j>>4),out var plant) && plant.Present ||
            Game.World.Tiles.BehaviorAt(i,j) is
            TileBehavior.Solid or TileBehavior.DeepWater or TileBehavior.Pit;
        return Stops(x+3,y+9) || Stops(x+12,y+9) || Stops(x+3,y+15) || Stops(x+12,y+15) ||
               Stops(x+8,y+9) || Stops(x+8,y+15);
    }

    // The field is in the picture (not the title, the file select, the credits; nor game over, that hides the ground).
    internal static bool Shown=>(TM_copy&2)!=0 && main_module_index is not (<6 or 0x14 or 0x19 or 0x1a);

    internal static void Draw()
    {
        if(Fields.Count==0 || !Shown || Game.World.IsIndoors || ModWorldRegistry.Instance.Current is not {} world)return;
        int phase=(int)(ModHooks.Frame/ShoreMotion.Ticks)&7;
        int reach=RegionScroll.Reach;
        if(RegionScroll.Visible is {} view)
            foreach(var n in view)
                if(n.X-BG2HOFS_copy2<=256+reach && n.X+n.Map.Width*16-BG2HOFS_copy2>=-reach &&
                   n.Y-BG2VOFS_copy2<=416 && n.Y+n.Map.Height*16-BG2VOFS_copy2>=-192 &&
                   Fields.TryGetValue(n.World,out var adjacent))
                    DrawScenery(adjacent,n.World,n.X,n.Y,phase);
        if(!Fields.TryGetValue(world,out var field))return;
        DrawScenery(field,world,0,0,phase);
        UpdateLiftables(field,world);
    }

    private static void DrawScenery(FieldTerrain field,ModWorld world,int dx,int dy,int phase)
    {
        if(field._phase!=phase)
        {
            field._phase=phase;
            foreach(var wave in field._waves)
                Game.World.Tiles.AdvanceBank(world,wave.X,wave.Y,wave.Image,phase);
        }
        int reach=RegionScroll.Reach;
        foreach(var item in field._props)
        {
            int left=item.X+dx-BG2HOFS_copy2;
            if(left>256+reach || left+item.Image.Width<-reach || item.Y+dy-BG2VOFS_copy2 is < -240 or > 464)continue;
            int x=item.X+dx,y=item.Y+dy;
            Game.Graphics.DrawWorldStanding(item.Image,item.Image.FrameCount>1?phase:0,x,y,item.Base+dy);
        }
    }

    private static void UpdateLiftables(FieldTerrain field,ModWorld world)
    {
        // Read the live map rather than infer a pickup from the player's
        // position. The same test handles a cut bush or an area re-entry.
        int reach=RegionScroll.Reach;
        foreach(var obj in field._liftables.Values)
        {
            int x=obj.X*16,y=obj.Y*16;
            if(x-BG2HOFS_copy2+16<-reach || x-BG2HOFS_copy2>256+reach || y-BG2VOFS_copy2 is < -64 or > 288)continue;
            // The newly selected world's map can still be decoding.
            if(obj.X>=64 && obj.X>=Triforge.ZeldaGame.OwBigArea.TilesWide ||
               obj.Y>=64 && obj.Y>=Triforge.ZeldaGame.OwBigArea.TilesHigh)continue;
            int tile=Game.World.Overworld.GetTile(obj.X,obj.Y);
            bool present=tile==obj.Native;
            obj.Broken=false;
            if(obj.Present==present)continue;
            Game.World.Tiles.AdvanceBank(world,x,y,obj.Frames,present?0:1);
            if(!present)obj.Lift();
            obj.Present=present;
        }
    }
}
