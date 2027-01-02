using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed record BookLayerDefinition
{
    public int Id {get;init;}
    public string Name {get;init;}
    public bool AboveActors {get;init;}=true;
    public bool Solid {get;init;}
    // Editor display and locking do not alter the saved game.
    public bool Visible {get;init;}=true;
    public bool Locked {get;init;}
}
internal sealed class BookLayerTiles
{
    public int Id {get;set;}
    public int Width {get;set;}
    public int Height {get;set;}
    public string Tiles {get;set;}
}
internal sealed class BookAreaLayers
{
    public int Area {get;set;}
    public int Size {get;set;}
    public List<BookLayerTiles> Layers {get;set;}=new();
}

/// <summary>Runtime overlays are independent pictures, not writes to BG1/BG2. This keeps native
/// ground/roof/crossing banks and their animation intact. Only flagged custom-field overlay cells
/// add solid ground collision; they are never new engine floors.</summary>
internal static class NumberedMapLayers
{
    private sealed record Stamp(int X,int Y,int Layer,bool Above,ModImage Image,int Frame);
    private static readonly Dictionary<(ModWorld World,bool Dark),Dictionary<(int X,int Y),List<Stamp>>> Maps=new();
    private static readonly Dictionary<(int Look,int Tile),ModImage> Native=new();
    internal static void Clear(){Maps.Clear();Native.Clear();}
    internal static int Count=>Maps.Values.Sum(map=>map.Values.Sum(c=>c.Count));
    internal static void Register(ModWorld world,bool dark,int originX,int originY,int width,int height,int look,
        List<BookLayerTiles> layers,List<BookLayerDefinition> defs,OwnTiles own)
    {
        if(layers==null||layers.Count==0||width<=0||height<=0||width>256||height>256)return;
        var key=(world,dark);
        if(!Maps.TryGetValue(key,out var buckets))Maps[key]=buckets=new();
        foreach(var d in defs.Where(d=>d.Id>=3&&d.Id<=32).OrderBy(d=>d.Id))
        {
            var stored=layers.FirstOrDefault(l=>l.Id==d.Id);
            if(stored==null||stored.Width!=width||stored.Height!=height)continue;
            foreach(var (x,y,id) in WorldBook.UpperCells(stored.Tiles,width,height))
            {
                int tile=id, source=look,frame=0;ModImage image;
                if(tile>=BookMap.KeptBase){source=BookMap.KeptLook(tile);tile=BookMap.GameTile(tile);}
                if(tile>=BookMap.OwnBase)
                {if(own==null||!own.Find(tile,out image,out frame,out _))continue;}
                else
                {
                    if(tile<0||tile>=Game.World.Overworld.Map16Count)continue;
                    var native=(source&0x7f,tile);
                    if(!Native.TryGetValue(native,out image))Native[native]=image=new ModImage(16,16,Game.Graphics.TilePixels((AreaId)native.Item1,tile,true));
                }
                int wx=originX+x*16,wy=originY+y*16;
                var cell=(wx>>9,wy>>9);
                if(!buckets.TryGetValue(cell,out var stamps))buckets[cell]=stamps=new();
                stamps.Add(new(wx,wy,d.Id,d.AboveActors,image,frame));
                if(d.Solid&&world!=null)Game.World.Tiles.SetOutdoors(world,wx,wy,2,2,TileBehavior.Solid);
            }
        }
    }
    internal static void Draw()
    {
        if(Maps.Count==0||!Game.World.IsPlaying||Game.World.IsIndoors||(Game.Memory.TM_copy&2)==0)return;
        var world=Game.World.ModWorlds.Current;
        DrawMap(world,world==null&&(Game.Memory.overworld_area_index&0x40)!=0,0,0);
#if TRIFORGE_ENGINE
        if(world!=null&&RegionScroll.Visible is {} view)
            foreach(var neighbor in view)
                if(neighbor.World!=world)DrawMap(neighbor.World,false,neighbor.X,neighbor.Y);
#endif
    }
    private static void DrawMap(ModWorld world,bool dark,int dx,int dy)
    {
        if(!Maps.TryGetValue((world,dark),out var buckets))return;
        int viewX=Game.Camera.X-dx,viewY=Game.Camera.Y-dy;
        int x0=(viewX-192)>>9,x1=(viewX+448)>>9,y0=(viewY-64)>>9,y1=(viewY+304)>>9;
        for(int cy=y0;cy<=y1;cy++)for(int cx=x0;cx<=x1;cx++)
            if(buckets.TryGetValue((cx,cy),out var stamps))
                foreach(var s in stamps)
                {
                    if(s.X<viewX-192||s.X>viewX+448||s.Y<viewY-64||s.Y>viewY+304)continue;
                    if(s.Above)Game.Graphics.DrawWorldInFront(s.Image,s.Frame,s.X+dx,s.Y+dy,3);
                    else Game.Graphics.DrawWorld(s.Image,s.Frame,s.X+dx,s.Y+dy,2);
                }
    }
}
