using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A versioned surface recipe, not a picture. Source tiles are read from the
/// player's game data. Mask bit (dy+1)*3+dx+1 describes a painted neighbour.
/// Algorithm 1 preserves the original Aza path blend's interpolated mask,
/// two-tone broken lip and alternating surface grain. Algorithm 2 retains
/// the original six surface palettes and quadratic multi-material blends.
/// </summary>
internal sealed record SurfaceRecipe(int Look, int Ground, int Material, int Mask, int Phase, int Algorithm = 1, string Region = null, int Column = 0, int Row = 0, int Variant = 0)
{
    public const int MaxTiles = 16384;
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valid => Look is >= 0 and < 128 && Ground is >= 0 and < 4096 && Mask is >= 0 and <= 511 &&
        (Algorithm == 1 && Material is >= 0 and < 4096 && (Mask & 16) != 0 && Phase is 0 or 1 ||
        Algorithm == 2 && Region?.Length <= 26 && RegionMaterial.ValidCode(Material) && Column is >= 0 and < 256 &&
        Row is >= 0 and < 256 && Variant is >= 0 and < 6 && RegionMaterial.TryCodes(Region, out var ids) && ids[4] == Material);

    internal uint[] Render(Func<int, int, uint[]> source, Func<int,uint[][]> palette=null)
    {
        if (!Valid) throw new InvalidDataException("Invalid or unsupported surface recipe.");
        if (Algorithm == 2)
        {
            RegionMaterial.TryCodes(Region,out var ids);
            return RegionMaterial.Render(this,ids,source,palette??LocalPalette);
        }
        var ground = source(Look, Ground);
        var material = source(Look, Material);
        if (ground?.Length != 256 || material?.Length != 256)
            throw new InvalidDataException("The local surface's source tile is missing.");
        bool On(int x, int y) => (Mask & (1 << ((y + 1) * 3 + x + 1))) != 0;
        var pixels = new uint[256];
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
        {
            int i = y*16+x, dx = x < 8 ? -1 : 1, dy = y < 8 ? -1 : 1;
            double u = Math.Abs(x-7.5)/16, v = Math.Abs(y-7.5)/16;
            bool a = On(dx, 0), b = On(0, dy), d = On(dx, dy);
            double value = (1-u)*(1-v)+(a?u*(1-v):0)+(b?v*(1-u):0)+(d?u*v:0);
            if (d && !a && !b) value = Math.Max(value, 0.88-1.55*Math.Abs(u-v));
            int grain = ((x*17+y*47+x*y*13+Phase*7)^(x*3+y*5))&31;
            value += (grain-15)*0.002;
            uint edge = ground[i], soil = material[Phase==0?i:i^15];
            pixels[i] = value<0.55 ? edge : value<0.60 ? Shade(edge,81) :
                value<0.655 ? Shade(edge,67) : value<0.70 ? Shade(soil,83) : soil;
        }
        return pixels;
    }

    private static uint Shade(uint c, int n)
    {
        uint Adjust(int shift) => (uint)Math.Clamp((int)((c>>shift)&255)*n/100,0,255)<<shift;
        return 0xff000000u|Adjust(0)|Adjust(8)|Adjust(16);
    }

    internal static uint[] LocalTile(int look, int tile)
    {
        if (tile >= Game.World.Overworld.Map16Count) throw new InvalidDataException("Surface source is absent from this game data.");
        return Game.Graphics.TilePixels((AreaId)look, tile, false);
    }

    internal static uint[][] LocalPalette(int look) => Game.Graphics.AreaPalette((AreaId)look);

    internal static List<uint[]> RenderAll(IReadOnlyList<SurfaceRecipe> recipes, Func<int,int,uint[]> source)
    {
        if (recipes.Count is < 1 or > MaxTiles) throw new InvalidDataException("Surface recipe count is out of range.");
        var cache = new Dictionary<(int,int),uint[]>();
        uint[] Get(int look,int tile)
        {
            if (!cache.TryGetValue((look,tile),out var px)) cache[(look,tile)] = px = source(look,tile);
            return px;
        }
        var palettes = new Dictionary<int,uint[][]>();
        uint[][] Palette(int look) => palettes.TryGetValue(look,out var p) ? p : palettes[look] = LocalPalette(look);
        return recipes.Select(r => r == null ? throw new InvalidDataException("Missing surface recipe.") : r.Render(Get,Palette)).ToList();
    }

    internal static ModImage Image(IReadOnlyList<SurfaceRecipe> recipes)
    {
        var tiles = RenderAll(recipes, LocalTile);
        int cols = Math.Min(32, tiles.Count), rows = (tiles.Count+cols-1)/cols;
        var px = new uint[cols*rows*256];
        for (int i=0;i<tiles.Count;i++)
            for(int y=0;y<16;y++) Array.Copy(tiles[i],y*16,px,(i/cols*16+y)*cols*16+i%cols*16,16);
        return new ModImage(cols*16,rows*16,px,16,16);
    }
}
