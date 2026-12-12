using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// Short clips of the player's own game for the launcher (a profile's picture, the home page's): when the screen has
/// shown a scene steadily (the same scenes as the HD effects' previews: water, a room lit by torches, the world
/// outdoors, the Dark World, the world map), 10 seconds of it, a picture every 3rd game frame (20 a second), made
/// 480 wide, kept in the profile's saves\moments\&lt;scene&gt;.tfclip (a zip: clip.json and its pictures as JPEG; the
/// launcher plays it from its start again once it ends). The pictures are encoded while it is taken, two a frame at
/// most (a picture is done with once written), so the game never stops for them. One clip a scene, taken again
/// after a day; none more often than every few minutes; never in a menu, a fade, turbo or the tests (unless
/// --TF_PREVIEWS). Never part of the game: only the player's own pictures, only on their computer.
/// </summary>
internal sealed class Moments
{
    private const int kSteady = 120;          // frames the scene must show before a clip starts
    private const int kEvery = 3;             // a picture every 3rd game frame: 20 a second
    private const int kPictures = 200;        // 10 seconds
    private const int kWidth = 480;
    private const double kGapMinutes = 5;
    private const double kKeepHours = 24;

    private EffectPreviews.Kind _seen, _recording;
    private int _for, _frame;
    private DateTime _last = DateTime.MinValue;
    private readonly List<Color[]> _pictures = new();
    private int _w, _h, _encoded;
    private ZipArchive _zip;
    private FileStream _file;
    private Texture2D _tex;
    private string _target;

    public static string Folder => Path.Combine(GameFolders.Saves, "moments");

    public void AfterGamePicture(GraphicsDevice gd, Rectangle picture, bool blocked)
    {
        try
        {
            var kind = blocked ? null : PreviewShots.Showing();
            if (_recording != null)
            {
                if (_pictures.Count < kPictures)
                {
                    if (kind != _recording)
                    {
                        Drop();   // the scene changed: no clip this time
                        return;
                    }
                    if (++_frame % kEvery == 0 && Grab(gd, picture) && _zip == null)
                        StartEncoding();
                }
                if (_zip != null)
                    EncodeSome(gd);
                return;
            }
            if (kind == null || kind != _seen)
            {
                _seen = kind;
                _for = 0;
                return;
            }
            bool tests = LaunchArgs.Has("TF_PREVIEWS");
            if (++_for < kSteady || (DateTime.Now - _last).TotalMinutes < (tests ? 0 : kGapMinutes) || Fresh(kind) && !tests)
                return;
            _recording = kind;
            _frame = 0;
            _pictures.Clear();
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("moments", $"clip not taken: {ex.Message}");
            Drop();
        }
    }

    private static string FileOf(EffectPreviews.Kind k) => Path.Combine(Folder, k.Name + ".tfclip");

    private static bool Fresh(EffectPreviews.Kind k)
    {
        string f = FileOf(k);
        return File.Exists(f) && (DateTime.Now - File.GetLastWriteTime(f)).TotalHours < kKeepHours;
    }

    // One picture of the game, read back and made kWidth wide (each pixel the mean of the square it covers).
    private bool Grab(GraphicsDevice gd, Rectangle picture)
    {
        var view = new Rectangle(0, 0, gd.PresentationParameters.BackBufferWidth, gd.PresentationParameters.BackBufferHeight);
        var r = Rectangle.Intersect(picture, view);
        if (r.Width < kWidth || r.Height < 64)
        {
            Drop();
            return false;
        }
        var data = new Color[r.Width * r.Height];
        gd.GetBackBufferData(r, data, 0, data.Length);
        int w = kWidth, h = (int)Math.Round(r.Height * (double)kWidth / r.Width) & ~1;
        if (_pictures.Count == 0)
            (_w, _h) = (w, h);
        var small = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int y0 = y * r.Height / h, y1 = Math.Max(y0 + 1, (y + 1) * r.Height / h);
            for (int x = 0; x < w; x++)
            {
                int x0 = x * r.Width / w, x1 = Math.Max(x0 + 1, (x + 1) * r.Width / w);
                int R = 0, G = 0, B = 0, n = 0;
                for (int sy = y0; sy < y1; sy++)
                    for (int sx = x0; sx < x1; sx++)
                    {
                        var c = data[sy * r.Width + sx];
                        R += c.R; G += c.G; B += c.B; n++;
                    }
                small[y * w + x] = new Color(R / n, G / n, B / n, 255);
            }
        }
        _pictures.Add(small);
        return true;
    }

    private void StartEncoding()
    {
        Directory.CreateDirectory(Folder);
        foreach (string left in Directory.GetFiles(Folder, "*.tfclip.tmp"))   // a clip cut short when the game quit
            try { File.Delete(left); } catch (IOException) { }
        _target = FileOf(_recording);
        _file = new FileStream(_target + ".tmp", FileMode.Create);
        _zip = new ZipArchive(_file, ZipArchiveMode.Create);
        var info = _zip.CreateEntry("clip.json");
        using (var s = info.Open())
            JsonSerializer.Serialize(s, new { scene = _recording.Name, fps = 60 / kEvery, width = _w, height = _h, pictures = kPictures, at = DateTime.Now });
        _encoded = 0;
    }

    private void EncodeSome(GraphicsDevice gd)
    {
        _tex ??= new Texture2D(gd, _w, _h);
        for (int i = 0; i < 2 && _encoded < _pictures.Count; i++, _encoded++)
        {
            _tex.SetData(_pictures[_encoded]);
            _pictures[_encoded] = null;   // (written: its memory given back)
            var e = _zip.CreateEntry($"{_encoded:000}.jpg", CompressionLevel.NoCompression);
            using var s = e.Open();
            _tex.SaveAsJpeg(s, _w, _h);
        }
        if (_encoded < kPictures)
            return;
        _zip.Dispose();
        _file.Dispose();
        File.Move(_target + ".tmp", _target, overwrite: true);
        GameLog.Log($"clip taken: {Path.GetFileName(_target)}");
        _last = DateTime.Now;
        _zip = null;
        _file = null;
        Drop();
    }

    private void Drop()
    {
        _recording = null;
        _pictures.Clear();
        _for = 0;
        if (_zip != null)
        {
            try { _zip.Dispose(); _file.Dispose(); File.Delete(_target + ".tmp"); } catch (IOException) { }
            _zip = null;
            _file = null;
        }
        if (_tex != null)
        {
            _tex.Dispose();
            _tex = null;
        }
    }
}
