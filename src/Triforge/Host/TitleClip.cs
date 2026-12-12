using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Host.Rendering;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// --TF_TITLECLIP=&lt;file&gt;: the launcher's picture of a game data no profile has a clip of yet, made when the
/// player adds a ROM. The game, its window never shown and silent (the launcher adds --TF_NOAUDIO), runs its intro
/// from power on with no button, as fast as it can and drawing nothing, until its title shows whole (the Triforce's
/// animation over, the sword down, the sky faded in); it draws that picture once into a picture of its own (not the
/// window's), writes it as a clip of the launcher's (Moments' format: a zip with clip.json and the picture as JPEG),
/// says so on its standard output ("clip done") and quits.
/// </summary>
internal sealed class TitleClip
{
    private const int kWidth = 960, kHeight = 540;
    private const uint kLatest = 3000;   // the picture taken there if the title never showed whole (a version's own intro)
    private const uint kSettle = 180;    // frames on the title before the picture (its last pieces drawn in)

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_HideWindow(IntPtr window);

    private readonly string _file;
    private uint _titleAt;

    private TitleClip(string file) => _file = Path.GetFullPath(file);

    /// <summary>The run asked for one (--TF_TITLECLIP), or null.</summary>
    public static TitleClip Requested() =>
        LaunchArgs.Get("TF_TITLECLIP") is { Length: > 0 } file ? new TitleClip(file) : null;

    /// <summary>It is written: the game may quit.</summary>
    public bool Done { get; private set; }

    /// <summary>The intro shows its title whole (a moment after it waits for the player): the frames run no more
    /// until the picture is taken.</summary>
    public bool AtTitle(uint frame)
    {
        if (frame >= kLatest || Ram.main_module_index != 0)
            return true;
        if (Ram.submodule_index < 8)
            return false;
        if (_titleAt == 0)
            _titleAt = frame;
        return frame >= _titleAt + kSettle;
    }

    /// <summary>The window kept hidden (called each update: the platform shows it once it runs).</summary>
    public static void Hide(GameWindow window)
    {
        try { SDL_HideWindow(window.Handle); }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
    }

    /// <summary>After the game's picture is made: once at the title, the HD passes drawn into a picture of its own,
    /// kept as the clip's one picture.</summary>
    public void AfterGamePicture(GraphicsDevice gd, ShaderPipeline shaders, Texture2D picture, Display display, uint frame, int w, int h)
    {
        if (Done || !AtTitle(frame))
            return;
        using var target = new RenderTarget2D(gd, kWidth, kHeight);
        var dest = display.PictureRect(new Viewport(0, 0, kWidth, kHeight), out _);
        shaders.Output = target;
        try
        {
            shaders.Draw(picture, dest, frame, w, h);
        }
        finally
        {
            shaders.Output = null;
            gd.SetRenderTarget(null);
        }
        Write(target);
        Done = true;
    }

    private void Write(RenderTarget2D target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file));
        using (var stream = new FileStream(_file + ".tmp", FileMode.Create))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            using (var s = zip.CreateEntry("clip.json").Open())
                JsonSerializer.Serialize(s, new { scene = "title", fps = 1, width = kWidth, height = kHeight, pictures = 1, at = DateTime.Now });
            using (var s = zip.CreateEntry("000.jpg", CompressionLevel.NoCompression).Open())
                target.SaveAsJpeg(s, kWidth, kHeight);
        }
        File.Move(_file + ".tmp", _file, overwrite: true);
        GameLog.Log($"title picture written: {_file}");
        Console.WriteLine("clip done");
    }
}
