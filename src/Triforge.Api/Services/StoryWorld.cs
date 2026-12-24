using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// A sprite the game places in an overworld area: its tile (16 pixels) from the area's top left (0-63 each way) and
/// its type (a game sprite; 0xF3 + n - 1: overlord n; 0xF4: the falling rocks' marker).
/// </summary>
/// <param name="X">Its place, x (16-pixel tiles from the area's top left).</param>
/// <param name="Y">Its place, y.</param>
/// <param name="Type">Its type: a game sprite type, or an overlord (0xF3 on).</param>
public readonly record struct AreaSprite(int X, int Y, SpriteId Type);

/// <summary>
/// What the game's overworld holds at each step of the story (<see cref="GameStory.WorldStep"/>), area by area: the
/// sprites it places, their graphics set and palette, the music. For every game file, from the next time an area
/// loads (set them in Load, or again on Game.Events.Game.FileStarted).
/// <para>Sprite sets: 0 steps 0-1 (the rainy night), 1 step 2 (soldiers by day), 2 step 3 (after Agahnim); areas
/// 0x00-0x3F the light world, 0x40-0x7F the dark world, 0x80-0x8F the special areas (Master Sword's grove,
/// Zora's Domain...).</para>
/// <para>Music and sprite graphics change by step in the light world only (areas 0x00-0x3F): music sets 0 steps 0-1
/// before the Master Sword, 1 step 2 before it, 2 steps 0-2 with it, 3 step 3; sprite graphics sets as the sprites'.
/// The dark world and the special areas have one of each (any set).</para>
/// </summary>
public sealed partial class StoryWorld
{
    /// <summary>The one StoryWorld (<c>Game</c> gives it).</summary>
    internal static readonly StoryWorld Instance = new();

    private StoryWorld() { }

    /// <summary>How many sprite sets (by story step).</summary>
    public int SpriteSetCount => 3;
    /// <summary>How many music sets (by story step).</summary>
    public int MusicSetCount => 4;
    /// <summary>How many areas the sets cover.</summary>
    public int AreaCount => 144;
    /// <summary>The light world's areas (the first ones).</summary>
    public int LightWorldAreaCount => 64;

    /// <summary>The sprites the game places in an area at a set.</summary>
    public IReadOnlyList<AreaSprite> Sprites(int set, AreaId area)
    {
        Check(set, SpriteSetCount, (int)area, AreaCount);
        var data = GameData.Instance.Assets.Get("kOverworldSprites");
        int o = BitConverter.ToUInt16(GameData.Instance.Assets.Get("kOverworldSpriteOffs"), (set * AreaCount + (int)area) * 2);
        var r = new List<AreaSprite>();
        for (; o + 2 < data.Length && data[o] != 0xff; o += 3)
            r.Add(new AreaSprite(data[o + 1], data[o], (SpriteId)data[o + 2]));
        return r;
    }

    /// <summary>Replaces the sprites the game places in an area at a set (none: an empty area).</summary>
    public void SetSprites(int set, AreaId area, IEnumerable<AreaSprite> sprites)
    {
        Check(set, SpriteSetCount, (int)area, AreaCount);
        var list = (sprites ?? Enumerable.Empty<AreaSprite>()).ToList();
        foreach (var s in list)
            if (s.X is < 0 or > 63 || s.Y is < 0 or > 63 || (int)s.Type is < 0 or > 0xff)
                throw new ArgumentOutOfRangeException(nameof(sprites), $"{s}: tiles 0-63, a type 0-0xFF");
        if (Sprites(set, area).SequenceEqual(list))
            return;
        var data = GameData.Instance.Assets.Get("kOverworldSprites");
        if (data.Length + list.Count * 3 + 1 > 0xc000)
            data = WithoutLostLists(data);
        if (data.Length + list.Count * 3 + 1 > 0xffff)
            throw new InvalidOperationException("the overworld's sprite lists are full (64 KB)");
        var b = new byte[data.Length + list.Count * 3 + 1];
        data.CopyTo(b, 0);
        int o = data.Length;
        foreach (var s in list)
        {
            b[o++] = (byte)s.Y; b[o++] = (byte)s.X; b[o++] = (byte)s.Type;
        }
        b[o] = 0xff;
        var offs = GameData.Instance.Assets.Get("kOverworldSpriteOffs");
        offs[(set * AreaCount + (int)area) * 2] = (byte)data.Length;
        offs[(set * AreaCount + (int)area) * 2 + 1] = (byte)(data.Length >> 8);
        GameData.Instance.Assets.Replace("kOverworldSprites", b);
        GameData.Instance.Assets.Replace("kOverworldSpriteOffs", offs);
    }

    // the lists the areas have now, one after the other: those replaced since are left out (a list set is a new one)
    private static byte[] WithoutLostLists(byte[] data)
    {
        var offs = GameData.Instance.Assets.Get("kOverworldSpriteOffs");
        var kept = new List<byte>();
        var moved = new Dictionary<int, int>();
        for (int i = 0; i + 1 < offs.Length; i += 2)
        {
            int from = BitConverter.ToUInt16(offs, i), end = from;
            if (!moved.TryGetValue(from, out int to))
            {
                while (end < data.Length && data[end] != 0xff)
                    end += 3;
                moved[from] = to = kept.Count;
                kept.AddRange(data[from..Math.Min(end, data.Length)]);
                kept.Add(0xff);
            }
            offs[i] = (byte)to;
            offs[i + 1] = (byte)(to >> 8);
        }
        var left = kept.ToArray();
        GameData.Instance.Assets.Replace("kOverworldSprites", left);
        GameData.Instance.Assets.Replace("kOverworldSpriteOffs", offs);
        return left;
    }

    /// <summary>
    /// The music track of an area at a music set. Every version of the game answers: one whose code chooses the
    /// overworld's music by its own rules (the Japanese ones) gives what those rules play there.
    /// </summary>
    public MusicTrack Music(int set, AreaId area)
    {
        Check(set, MusicSetCount, (int)area, AreaCount);
        if (HasNoSongList())
            return (MusicTrack)ZeldaGame.Overworld.SongListByRules(set, (int)area);
        return (MusicTrack)((int)area < LightWorldAreaCount ? GameData.Instance.Assets.Get("kOwMusicSets")[set * 64 + (int)area]
            : GameData.Instance.Assets.Get("kOwMusicSets2")[(int)area - LightWorldAreaCount]);
    }

    /// <summary>
    /// Sets the music track of an area at a music set (the dark world's and special areas': at every set). On a version
    /// whose code chooses the music by its own rules, the areas' list (what those rules play, with this change) is
    /// played from then on, as the other versions do.
    /// </summary>
    public void SetMusic(int set, AreaId area, MusicTrack track)
    {
        Check(set, MusicSetCount, (int)area, AreaCount);
        if ((int)track is < 0 or > 0xff)
            throw new ArgumentOutOfRangeException(nameof(track));
        if (ZeldaGame.GameCode.Has(ZeldaGame.CodeDifference.OverworldMusicByRules))
        {
            if (HasNoSongList())
            {
                // the list those rules amount to, then this change in it
                var l1 = new byte[256];
                var l2 = new byte[96];
                for (int s = 0; s < 4; s++)
                    for (int a = 0; a < LightWorldAreaCount; a++)
                        l1[s * 64 + a] = ZeldaGame.Overworld.SongListByRules(s, a);
                for (int a = 0; a < 96; a++)
                    l2[a] = ZeldaGame.Overworld.SongListByRules(3, LightWorldAreaCount + a);
                GameData.Instance.Assets.Replace("kOwMusicSets", l1);
                GameData.Instance.Assets.Replace("kOwMusicSets2", l2);
            }
            Triforge.Modding.ModHost.World.PlaysSongList = true;
        }
        string name = (int)area < LightWorldAreaCount ? "kOwMusicSets" : "kOwMusicSets2";
        var b = GameData.Instance.Assets.Get(name);
        b[(int)area < LightWorldAreaCount ? set * 64 + (int)area : (int)area - LightWorldAreaCount] = (byte)(int)track;
        GameData.Instance.Assets.Replace(name, b);
    }

    // a version whose code chooses the music by rules has no list of its own in its data until a mod gives one
    private static bool HasNoSongList() =>
        ZeldaGame.GameCode.Has(ZeldaGame.CodeDifference.OverworldMusicByRules) && !Triforge.Modding.ModHost.World.PlaysSongList;

    /// <summary>The sprite graphics set and sprite palette of an area at a sprite set.</summary>
    public (int Graphics, int Palette) SpriteGraphics(int set, AreaId area)
    {
        Check(set, SpriteSetCount, (int)area, LightWorldAreaCount * 2);
        int i = GfxIndex(set, (int)area);
        return (GameData.Instance.Assets.Get("kOverworldSpriteGfx")[i], GameData.Instance.Assets.Get("kOverworldSpritePalettes")[i]);
    }

    /// <summary>
    /// Sets the sprite graphics set and sprite palette of an area at a sprite set (the dark world's: at every set),
    /// e.g. for the sprites <see cref="SetSprites"/> places (game sprites need their graphics in the set).
    /// </summary>
    public void SetSpriteGraphics(int set, AreaId area, int graphics, int palette)
    {
        Check(set, SpriteSetCount, (int)area, LightWorldAreaCount * 2);
        int i = GfxIndex(set, (int)area);
        var g = GameData.Instance.Assets.Get("kOverworldSpriteGfx");
        var p = GameData.Instance.Assets.Get("kOverworldSpritePalettes");
        g[i] = (byte)graphics;
        p[i] = (byte)palette;
        GameData.Instance.Assets.Replace("kOverworldSpriteGfx", g);
        GameData.Instance.Assets.Replace("kOverworldSpritePalettes", p);
    }

    // Sprite_LoadGraphicsProperties: the light world's 64 per set, the dark world's 64 from 0xC0.
    private int GfxIndex(int set, int area) => area < LightWorldAreaCount ? set * 64 + area : 0xc0 + area - LightWorldAreaCount;

    private void Check(int set, int sets, int area, int areas)
    {
        if (set < 0 || set >= sets)
            throw new ArgumentOutOfRangeException(nameof(set), $"0-{sets - 1}");
        if (area < 0 || area >= areas)
            throw new ArgumentOutOfRangeException(nameof(area), $"0-0x{areas - 1:X}");
    }
}
