using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation.Settings;

namespace Triforge.Presentation;

/// <summary>
/// Dev aid (the trailer's rushes): TF_REC="OUT.mp4,FROM" with a TF_SHOT run records every picture from game frame FROM
/// to the run's last shot, one picture per game frame (the game runs in lockstep, not by the clock), into OUT.mp4
/// through ffmpeg (TF_FFMPEG, else "ffmpeg" on the path), and the game's sound of each frame into OUT.wav. Nothing of it
/// runs without TF_REC.
/// </summary>
internal static class Recorder
{
    // The game's sound: 534 samples a frame at 32 kHz, so 801 at 48 kHz (the file says 48060 Hz: 801 x 60).
    public const int SamplesPerFrame = 801, Channels = 2;

    private static Process s_ffmpeg;
    private static Stream s_video;
    private static FileStream s_audio;
    private static string s_out;
    private static uint s_from;
    private static byte[] s_pixels = Array.Empty<byte>();
    private static readonly short[] s_sound = new short[SamplesPerFrame * Channels];
    private static int s_w, s_h;

    public static bool Active { get; private set; }

    // TF_FAST=1 (a TF_SHOT run): the frames between two pictures run at once, none drawn (looking over a long replay).
    private static readonly bool s_fast = Triforge.LaunchArgs.Get("TF_FAST") == "1";

    /// <summary>The game frame to run to at once, without drawing (0: none).</summary>
    public static uint SkipTo(uint frame, uint nextShot)
    {
        if (Active && frame + 1 < s_from)
            return s_from - 1;
        if (s_fast && nextShot > frame)
            return nextShot;
        return 0;
    }

    public static void Init()
    {
        InitHide();
        string rec = Triforge.LaunchArgs.Get("TF_REC");
        if (string.IsNullOrEmpty(rec))
            return;
        var parts = rec.Split(',');
        s_out = parts[0];
        s_from = parts.Length > 1 ? uint.Parse(parts[1]) : 0;
        Active = true;
    }

    /// <summary>TF_RECHIDE="LAYERS[,FROM-TO,...]": the BG layers (bits: 1 BG1 ... 4 BG3 the HUD) and the sprite tiles
    /// FROM-TO (hex; Link: 0-1f, his shadow 28, 38, 6c, 6e) left out of the picture, the game itself untouched.</summary>
    public static void InitHide()
    {
        var h = Triforge.LaunchArgs.Get("TF_RECHIDE");
        if (string.IsNullOrEmpty(h))
            return;
        var p = h.Split(',');
        Triforge.Snes.Ppu.recHiddenLayers = Convert.ToInt32(p[0], 16);
        for (int i = 1; i < p.Length; i++)
        {
            var r = p[i].Split('-');
            Triforge.Snes.Ppu.recHiddenObjs ??= new bool[512];
            for (int c = Convert.ToInt32(r[0], 16); c <= Convert.ToInt32(r[^1], 16); c++)
                Triforge.Snes.Ppu.recHiddenObjs[c] = true;
        }
    }

    // TF_TRACE=FILE: where the game is every 30 frames (frame module area room x y), to find where two runs part.
    private static readonly StreamWriter s_trace = Triforge.LaunchArgs.Get("TF_TRACE") is { Length: > 0 } t
        ? new StreamWriter(t) { AutoFlush = true } : null;

    // TF_RAMDUMP="FROM-TO,FILE": the whole WRAM after each game frame FROM-TO appended to FILE (to find where two runs part).
    private static readonly (uint From, uint To, string File)? s_ramDump = Triforge.LaunchArgs.Get("TF_RAMDUMP") is { Length: > 0 } rd
        ? (uint.Parse(rd.Split(',')[0].Split('-')[0]), uint.Parse(rd.Split(',')[0].Split('-')[1]), rd.Split(',')[1]) : null;

    public static void Trace(uint frame)
    {
        if (s_ramDump is var (rf, rt, rfile) && frame >= rf && frame <= rt)
            using (var f = new FileStream(rfile, frame == rf ? FileMode.Create : FileMode.Append))
                f.Write(Triforge.ZeldaGame.Ram.g_ram, 0, 0x2000);   // the low WRAM: the game's state
        if (s_trace == null || frame % 30 != 0)
            return;
        s_trace.WriteLine($"{frame} {Triforge.ZeldaGame.Ram.main_module_index:x2} {Triforge.ZeldaGame.Ram.overworld_area_index:x2} " +
                          $"{Triforge.ZeldaGame.Ram.dungeon_room_index:x3} {Triforge.ZeldaGame.Ram.link_x_coord} {Triforge.ZeldaGame.Ram.link_y_coord}");
    }

    // TF_RECSET="FRAME:Key=Choice,Key=Choice;FRAME:...": settings (the options' keys, e.g. EnhWater=1) changed live at
    // those game frames, as the options menu would (the trailer's before / after shots).
    private static readonly List<(uint Frame, string Key, int Choice)> s_sets = ParseSets();

    private static List<(uint, string, int)> ParseSets()
    {
        var l = new List<(uint, string, int)>();
        foreach (var at in (Triforge.LaunchArgs.Get("TF_RECSET") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = at.Split(':');
            foreach (var kv in p[1].Split(','))
                l.Add((uint.Parse(p[0]), kv.Split('=')[0], int.Parse(kv.Split('=')[1])));
        }
        return l;
    }

    public static void ApplySets(uint frame)
    {
        foreach (var (f, key, choice) in s_sets)
            if (f == frame && GameSettings.All.Find(x => x.Key == key) is { } st)
                GameSettings.Choose(st, choice);
    }

    /// <summary>The sound of the game frame just run (from FROM on).</summary>
    public static void OnGameFrame(uint frame)
    {
        if (!Active)
            return;
        Triforge.ZeldaGame.ZeldaRtl.RenderAudio(s_sound, SamplesPerFrame, Channels);   // every frame: the music goes on
        Triforge.ZeldaGame.Audio.DiscardUnusedAudioFrames();
        if (frame < s_from)
            return;
        if (s_audio == null)
        {
            s_audio = File.Create(Path.ChangeExtension(s_out, ".wav"));
            s_audio.Write(new byte[44]);
        }
        var bytes = new byte[s_sound.Length * 2];
        Buffer.BlockCopy(s_sound, 0, bytes, 0, bytes.Length);
        s_audio.Write(bytes);
    }

    /// <summary>The picture just drawn (once a game frame from FROM on ran).</summary>
    public static void OnDraw(GraphicsDevice gd, uint frame)
    {
        if (!Active || frame < s_from)
            return;
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        if (s_ffmpeg == null)
        {
            (s_w, s_h) = (w, h);
            s_pixels = new byte[w * h * 4];
            var psi = new ProcessStartInfo(Triforge.LaunchArgs.Get("TF_FFMPEG") ?? "ffmpeg",
                $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r 60 -i - -c:v libx264 -preset fast -crf 12 " +
                $"-pix_fmt yuv420p \"{s_out}\"")
            { RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true };
            s_ffmpeg = Process.Start(psi);
            s_video = s_ffmpeg.StandardInput.BaseStream;
        }
        if (w != s_w || h != s_h)
            return;   // the window changed size: not recorded
        gd.GetBackBufferData(s_pixels);
        s_video.Write(s_pixels);
    }

    public static void Finish()
    {
        if (!Active)
            return;
        Active = false;
        if (s_ffmpeg != null)
        {
            s_video.Close();
            s_ffmpeg.WaitForExit();
        }
        if (s_audio != null)
        {
            int data = (int)s_audio.Length - 44, rate = SamplesPerFrame * 60;
            s_audio.Position = 0;
            using var bw = new BinaryWriter(s_audio, System.Text.Encoding.ASCII, true);
            bw.Write("RIFF"u8); bw.Write(36 + data); bw.Write("WAVE"u8);
            bw.Write("fmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)Channels); bw.Write(rate);
            bw.Write(rate * Channels * 2); bw.Write((short)(Channels * 2)); bw.Write((short)16);
            bw.Write("data"u8); bw.Write(data);
            s_audio.Close();
        }
    }
}
