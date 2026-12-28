using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Triforge.Modding;

/// <summary>Original Aza surface textures and multi-material RegionEdge, made exclusively from local source tiles and palettes.</summary>
internal static class RegionMaterial
{
    internal static readonly string[] Names = { "Sampled ground and surface", "Dirty grass", "Dry dirt", "Rocky ground", "Gravel", "Sand", "Mud", "Restore local ground" };
    internal static bool ValidCode(int code) => code == 0 || code is >=32 and <=37;
    internal static bool TryCodes(string text,out int[] ids)
    {
        ids = null;
        if(string.IsNullOrEmpty(text) || text.Length>26)return false;
        var parts=text.Split(',');
        if(parts.Length!=9)return false;
        ids=new int[9];
        for(int i=0;i<9;i++)if(!int.TryParse(parts[i],out ids[i])||!ValidCode(ids[i]))return false;
        return true;
    }

    internal static uint[] Render(SurfaceRecipe r,int[] ids,Func<int,int,uint[]> source,Func<int,uint[][]> palette)
    {
        uint[] Read(int id)
        {
            var px=source(r.Look,id);
            if(px?.Length!=256)throw new InvalidDataException("A source surface is missing from local game data.");
            return px;
        }
        var colors=palette(r.Look);
        var inks=new uint[9][];
        for(int i=0;i<9;i++)
        {
            int prev=Array.IndexOf(ids,ids[i],0,i);
            inks[i]=prev>=0?inks[prev]:ids[i]==0?Read(r.Ground):SurfaceArt(ids[i]-20,r.Variant,Read,colors);
        }
        if(ids.All(x=>x==ids[4]))return inks[4].ToArray();
        var fixedEdge=Enumerable.Range(0,9).Select(i=>(r.Mask&(1<<i))!=0).ToArray();
        return RegionEdge((r.Column,r.Row),ids,inks,fixedEdge);
    }

    private static double Weight(int d,double u)=>d switch {0=>.5*(1-u)*(1-u),1=>.5+u-u*u,_=>.5*u*u};
    private static uint Shade(uint c,int n)
    {
        uint Adjust(int shift)=>(uint)Math.Clamp((int)((c>>shift)&255)*n/100,0,255)<<shift;
        return 0xff000000u|Adjust(0)|Adjust(8)|Adjust(16);
    }

    private static uint[] SurfaceArt(int kind,int v, Func<int,uint[]> FieldTile, uint[][] colors)
    {

        if(kind==0)return FieldTile(52);
        var dirt=FieldTile(v%3==0?171:198);
        var baseDirt=FieldTile(198);
        var chips=FieldTile(171);
        uint field=FieldTile(52)[0],loam=baseDirt[0];
        uint[] result=new uint[256];
        var earth=colors[2];
        var rock=colors[5];
        for(int i=0;i<256;i++)
        {
            int j=i^(v%2==0?0:15)^(v>=3?240:0);
            uint c=dirt[j];
            result[i]=kind switch {
                12=>Tint(field,c,c==loam?37:69),
                13=>c,
                14 or 15=>Tint(c,rock[2],kind==14?49:31),
                16=>Tint(c,earth[12],65),
                _=>Tint(c,earth[2],53)};
        }
        if(kind is 14 or 15)
        {
            // Offset the small stone already drawn into the earth tile.
            int count=kind==14?2:1;
            for(int n=0;n<count;n++)
                for(int j=7;j<16;j++)for(int i=8;i<16;i++)
                {
                    uint c=chips[16*j+i];if(c==loam)continue;
                    int x=(i+3*v+7*n)&15,y=(j+v*5+n*6)&15;
                    result[y*16+x]=Tint(c,rock[2],kind==14?38:21);
                }
        }
        return result;
    }

    private static uint Tint(uint a,uint b,int amount)
    {
        // Stay on the 5-bit colour steps used by the source palettes.
        uint C(int s)
        {
            int n=((int)(a>>s&255)*(100-amount)+(int)(b>>s&255)*amount+50)/100;
            return (uint)(n&248|n>>5)<<s;
        }
        return 0xff000000|C(0)|C(8)|C(16);
    }

    internal static int Fleck(int x,int y,int n=0)
    {
        uint a=unchecked((uint)(x*1327217885+y*668265263+n*374761393));
        a=unchecked((a^(a>>13))*1274126177u);
        return (int)((a^(a>>16))&255);
    }

    private static uint[] RegionEdge((int X,int Y) p,int[] ids,uint[][] inks,bool[] fixedEdge,int blend=68)
    {
        var tile=new uint[256];
        Span<int> slot=stackalloc int[9];
        Span<double> votes=stackalloc double[9];
        for(int n=0;n<9;n++)slot[n]=Array.IndexOf(ids,ids[n]);
        for(int y=0;y<16;y++)for(int x=0;x<16;x++)
        {
            int wx=p.X*16+x,wy=p.Y*16+y,pos=y*16+x;
            votes.Clear();
            double u=(x+.5)/16,v=(y+.5)/16;
            for(int j=0;j<3;j++)for(int i=0;i<3;i++)
                votes[slot[3*j+i]]+=Weight(i,u)*Weight(j,v)*(fixedEdge[3*j+i]?1.85:1);
            int a=-1,b=-1;
            for(int k=0;k<9;k++)
            {
                if(slot[k]!=k)continue;
                if(a<0 || votes[k]>votes[a]){b=a;a=k;}
                else if(b<0 || votes[k]>votes[b])b=k;
            }
            if(b<0 || votes[a]-votes[b]>.68){tile[pos]=inks[a][pos];continue;}
            // Perturb the seam in world pixels, independent of which side
            // was painted first. Avoid gradients that blur the pixel art.
            int lo=Math.Min(ids[a],ids[b]),hi=Math.Max(ids[a],ids[b]);
            int grain=Fleck(wx,wy,5),clump=Fleck(wx>>1,wy>>1,9);
            double ripple=.63*Math.Sin(wx*.48+wy*.29)+.44*Math.Sin(wx*.26-wy*.56)
                +(clump-128)*.003+(grain-128)*.0016;
            double d=(votes[a]-votes[b])*8.5+(ids[a]==lo?ripple:-ripple);
            if(blend!=68)d*=Math.Pow(2,(68-blend)*.019);
            if(d<0){(a,b)=(b,a);d=-d;}
            int k1=ids[a];
            uint c=inks[a][pos],other=inks[b][pos];
            // Both sides must agree on one lip even when they are from the
            // same family (e.g. broken stone meeting gravel or shale).
            static int Family(int k)=>k switch {
                2 or 11 or 13 or 14 or 15 or 34 or 35=>3,4 or 5 or 12 or 37=>2,6 or 7 or 36=>1,_=>0};
            int edge=Family(lo)>Family(hi)?lo:hi;
            int family=Family(edge);
            bool inner=k1==edge;
            int grain2=Fleck((wx+1)>>1,(wy+1)>>1,14);
            if(c==other){tile[pos]=c;continue;}
            if(family==3)
            {
                if(inner && d<1.1)c=Shade(c,57);
                else if(inner && d<2.15)c=Shade(c,80);
                else if(inner && d<3.45 && clump>55)c=Shade(c,123);
                else if(!inner && d<1.1)c=Tint(c,other,45);
                else if(!inner && d<4.3 && grain2>222)c=Shade(other,grain>89?96:73);
            }
            else if(family==2)
            {
                if(inner && d<1.15)c=Shade(c,72);
                else if(inner && d<2.45)c=Tint(c,other,25);
                else if(!inner && d<1.4)c=Tint(c,other,48);
                else if(d<3.8 && grain2>214)c=Tint(c,other,grain>130?37:68);
            }
            else if(family==1)
            {
                if(d<.92)c=Tint(c,other,inner?28:54);
                else if(!inner && d<2.25)c=Tint(c,other,33);
                else if(!inner && d<4.5 && grain>202)c=Tint(c,other,51);
                else if(inner && d<1.75)c=Shade(c,112);
            }
            else
            {
                if(inner && d<1.3)c=Shade(c,82);
                else if(!inner && d<1.35)c=Tint(c,other,55);
                else if(d<3.7 && grain2>212)c=Tint(c,other,55);
            }
            tile[pos]=c;
        }
        return tile;
    }
}
