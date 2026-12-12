using System;
using System.Collections.Generic;
using System.IO;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A look made in the map editor's database (<see cref="GameDatabase.LookData"/>): its own pictures in free colours,
/// animated. For a game sprite, the animation shown is the one given to the picture the game draws now (its
/// sprite_graphics and sprite_D), else the one given for every other picture, else the game's own picture; for an effect
/// (an ancilla) the one given for every picture. A frame is drawn with the sprite's place where the game's is.
/// </summary>
internal sealed class DatabaseLook : ILook
{
    private readonly ModImage _image;
    private readonly GameDatabase.LookData _data;
    private readonly Dictionary<string, (int[] Frames, int[] Times, int Total)> _anims = new(StringComparer.Ordinal);

    private DatabaseLook(ModImage image, GameDatabase.LookData data)
    {
        _image = image;
        _data = data;
        foreach (var a in data.Animations)
        {
            if (a.Frames.Count == 0) continue;
            var times = new int[a.Frames.Count];
            int total = 0;
            for (int i = 0; i < times.Length; i++) { times[i] = Math.Max(1, i < a.Times.Count ? a.Times[i] : 8); total += times[i]; }
            _anims[a.Name] = (a.Frames.ToArray(), times, total);
        }
    }

    /// <summary>The look, its picture read from the database's folder; null when it cannot be read (logged).</summary>
    public static DatabaseLook Make(GameDatabase.LookData data, string folder, int sprite)
    {
        string path = Path.Combine(folder, data.Picture ?? "");
        if (string.IsNullOrEmpty(data.Picture) || !File.Exists(path))
        {
            Game.Log.Write("database", $"look of {(sprite >= 0 ? $"sprite 0x{sprite:X2}" : "an effect")}: no picture {data.Picture}");
            return null;
        }
        try { return new DatabaseLook(ModImage.Load(path, Math.Max(1, data.FrameWidth), Math.Max(1, data.FrameHeight)), data); }
        catch (Exception e) { Game.Log.Write("database", $"{path}: not read ({e.Message})"); return null; }
    }

    public void Draw(Actor actor, int priority)
    {
        string anim = _data.Otherwise;
        if (actor is Sprite s && s.Slot >= 0 && s.Slot < 16)
        {
            string key = $"{Game.Memory.sprite_graphics[s.Slot]}:{Game.Memory.sprite_D[s.Slot]}";
            if (_data.Shows.TryGetValue(key, out var shown)) anim = shown;
        }
        if (string.IsNullOrEmpty(anim) || !_anims.TryGetValue(anim, out var a))
        {
            DrawGame(priority);
            return;
        }
        int t = Game.Memory.frame_counter % a.Total, n = 0;
        while (t >= a.Times[n]) { t -= a.Times[n]; n++; }
        Game.Graphics.DrawWorld(_image, a.Frames[n], actor.X - _data.OriginX, actor.Y - _data.OriginY - actor.Z, priority);
    }

    // the game's own picture, as the game drew it this frame (its OAM pieces, hidden for the look)
    private static void DrawGame(int priority)
    {
        Game.Graphics.DrawGamePicture();
    }
}
