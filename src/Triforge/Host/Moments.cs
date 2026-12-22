using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Triforge.Diagnostics;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// A short clip of the player's own game for the launcher (a profile's picture, the home page's): after 5 to 15 minutes
/// of play, drawn at random (else every player's would be the same moment of the game's start), once the screen has shown
/// a scene steadily (the same scenes as the HD effects' previews: water, a room lit by torches, the world
/// outdoors, the Dark World, the world map), 10 seconds of it, a picture every 3rd game frame (20 a second), made
/// 480 wide, kept in the profile's saves\moments\&lt;scene&gt;.tfclip (a zip: clip.json and its pictures as JPEG; the
/// launcher plays it from its start again once it ends). The game must not be felt to slow down for it: the pictures are
/// made small by the graphics card (<see cref="PictureGrab"/>), encoded and written beside the game. A
/// profile that has its clip is never filmed again; none in a menu, a fade, turbo or the tests (unless
/// --TF_PREVIEWS). Never part of the game: only the player's own pictures, only on their computer.
/// </summary>
internal sealed class Moments
{
    private const int kSteady = 120;          // pictures the scene must show before a clip starts
    private const int kEvery = 3;             // a picture every 3rd game frame: 20 a second
    private const int kPictures = 200;        // 10 seconds
    private const int kWidth = 480;
    private const int kSoonest = 5 * 60 * 60, kLatest = 15 * 60 * 60;   // game frames played before it: 5 to 15 minutes

    // A clip being taken: its pictures, encoded beside the game in their order.
    private sealed class Clip
    {
        public EffectPreviews.Kind Scene;
        public uint Next;       // the game frame of its next picture
        public int Asked, Width, Height;
        public readonly List<Task<byte[]>> Pictures = new();
    }

    private EffectPreviews.Kind _seen;
    private Clip _taking;
    private int _for;
    private uint? _from;    // the game frame it may start at
    private bool _done;   // the profile has its clip: nothing to look at any more

    public static string Folder => Path.Combine(GameFolders.Saves, "moments");

    /// <summary>Before the game's picture of this frame is drawn: asks for it when a clip wants it.</summary>
    public void Look(PictureGrab grab, uint frame, bool blocked)
    {
        if (_done)
            return;
        var kind = blocked ? null : PreviewShots.Showing();
        if (_taking is { } clip)
        {
            if (clip.Asked >= kPictures)
                return;   // (its last ones on their way)
            if (kind != clip.Scene)
            {
                _taking = null;   // the scene changed: no clip this time
                _for = 0;
                return;
            }
            if (frame < clip.Next)
                return;
            clip.Next = frame + kEvery;
            clip.Asked++;
            grab.Ask(kWidth, (pixels, w, h) => Take(clip, pixels, w, h));
            return;
        }
        if (kind == null || kind != _seen)
        {
            _seen = kind;
            _for = 0;
            return;
        }
        if (++_for < kSteady)
            return;
        _for = 0;
        if (Directory.Exists(Folder) && Directory.EnumerateFiles(Folder, "*.tfclip").Any())
        {
            _done = true;
            return;
        }
        _from ??= frame + (uint)(LaunchArgs.Has("TF_PREVIEWS") ? 0 : Random.Shared.Next(kSoonest, kLatest + 1));
        if (frame < _from)
            return;
        _taking = new Clip { Scene = kind, Next = frame };
    }

    private void Take(Clip clip, Color[] pixels, int w, int h)
    {
        if (clip != _taking)
            return;   // (dropped meanwhile)
        if (clip.Pictures.Count == 0)
            (clip.Width, clip.Height) = (w, h);
        else if ((w, h) != (clip.Width, clip.Height))
        {
            _taking = null;   // the window changed size
            return;
        }
        clip.Pictures.Add(Task.Run(() =>
        {
            using var m = new MemoryStream();
            ImageFiles.WriteJpeg(m, pixels, w, h);
            return m.ToArray();
        }));
        if (clip.Pictures.Count < kPictures)
            return;
        _taking = null;
        _done = true;
        Task.Run(() => Write(clip));
    }

    private static string FileOf(EffectPreviews.Kind k) => Path.Combine(Folder, k.Name + ".tfclip");

    private static async Task Write(Clip clip)
    {
        try
        {
            var pictures = await Task.WhenAll(clip.Pictures);
            Directory.CreateDirectory(Folder);
            foreach (string left in Directory.GetFiles(Folder, "*.tfclip.tmp"))   // a clip cut short when the game quit
                try { File.Delete(left); } catch (IOException) { }
            string file = FileOf(clip.Scene);
            using (var stream = new FileStream(file + ".tmp", FileMode.Create))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                using (var s = zip.CreateEntry("clip.json").Open())
                    JsonSerializer.Serialize(s, new { scene = clip.Scene.Name, fps = 60 / kEvery, width = clip.Width, height = clip.Height, pictures = pictures.Length, at = DateTime.Now });
                for (int i = 0; i < pictures.Length; i++)
                    using (var s = zip.CreateEntry($"{i:000}.jpg", CompressionLevel.NoCompression).Open())
                        s.Write(pictures[i]);
            }
            File.Move(file + ".tmp", file, overwrite: true);
            GameLog.Log($"clip taken: {Path.GetFileName(file)}");
        }
        catch (Exception ex) { GameLog.LogOnce("moments", $"clip not taken: {ex.Message}"); }
    }
}
