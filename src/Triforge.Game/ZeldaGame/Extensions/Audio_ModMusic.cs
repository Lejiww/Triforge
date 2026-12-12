using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): music a mod brings, in a usual format: .ogg, .mp3, .wav, or MSU-1 .pcm. The file is decoded once
/// (in the background, then kept) to the game's output rate in stereo, and loops from its loop point (given, or the
/// .pcm header's, else the start). While it plays the game's own music is paused and the tracks the game asks for
/// meanwhile are kept; stopping it plays the last one again. Nothing here runs unless a mod plays music.
/// </summary>
public static partial class Audio
{
    private sealed class ModTrack
    {
        public short[] Samples;   // interleaved stereo at the output rate
        public int LoopFrame;     // frame to loop back to; -1: plays once
    }

    private static readonly Dictionary<string, Task<ModTrack>> s_modTracks = new();
    private static Task<ModTrack> s_modPlaying;
    private static int s_modPos;              // frame playing
    private static int s_modLoopOverride;     // -2: the file's own, -1: once, else a frame
    private static bool s_modActive;
    private static byte s_gameTrackDuringMod;

    // Tracks of the game a mod replaced (track -> file, loop) and the replaced track playing now (-1: none).
    private static readonly Dictionary<int, (string path, double? loop)> s_musicReplaced = new();
    private static int s_replacing = -1;
    // The game data's own volumes of the files replacing tracks and effects (1: as the file is), and the music playing's.
    private static readonly Dictionary<int, float> s_musicVolumes = new();
    private static readonly Dictionary<(int, int), float> s_effectVolumes = new();
    private static float s_modVolume = 1;

    /// <summary>The volume of the file replacing a track (music) or an effect (channel * 256 + id): 0-2, 1 as the file is.</summary>
    public static void SetReplacedVolume(bool music, int key, float volume)
    {
        volume = Math.Clamp(volume, 0, 2);
        ZeldaApuLock();
        if (music) { if (volume == 1) s_musicVolumes.Remove(key); else s_musicVolumes[key] = volume; }
        else { if (volume == 1) s_effectVolumes.Remove((key >> 8, key & 0xff)); else s_effectVolumes[(key >> 8, key & 0xff)] = volume; }
        ZeldaApuUnlock();
    }

    /// <summary>A mod's music is playing (or loading to play).</summary>
    public static bool ModMusicPlaying => s_modActive;

    /// <summary>
    /// Plays a mod's music file instead of the game's music. <paramref name="loopSeconds"/>: where it loops back to
    /// (null: the file's loop point, the start for most files; negative: it plays once). False when the file does
    /// not exist or its format is unknown.
    /// </summary>
    public static bool PlayModMusic(string path, double? loopSeconds = null)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (!File.Exists(path) || ext is not (".ogg" or ".mp3" or ".wav" or ".pcm"))
            return false;
        int rate = Math.Clamp((int)Config.Instance.AudioFreq, 11025, 48000);
        ZeldaApuLock();
        try
        {
            if (!s_modTracks.TryGetValue(path, out var task))
                s_modTracks[path] = task = Task.Run(() => DecodeModTrack(path, ext, rate));
            if (s_replacing >= 0)
            {
                s_gameTrackDuringMod = (byte)s_replacing;   // a mod's own music over a replaced track: back to it after
                s_replacing = -1;
            }
            else if (!s_modActive)
                s_gameTrackDuringMod = Ram.music_unk1;
            s_modPlaying = task;
            s_modPos = 0;
            s_modLoopOverride = loopSeconds is double s ? (s < 0 ? -1 : (int)(s * rate)) : -2;
            s_modVolume = 1;
            s_modActive = true;
            zelda_apu_write(SnesRegs.APUI00, 0xf0);   // pause the game's music
            return true;
        }
        finally { ZeldaApuUnlock(); }
    }

    /// <summary>Stops a mod's music; the game's music comes back (the last track it asked for).</summary>
    public static void StopModMusic()
    {
        if (!s_modActive)
            return;
        ZeldaApuLock();
        s_modActive = false;
        s_modPlaying = null;
        ZeldaApuUnlock();
        if (s_gameTrackDuringMod != 0)
            ZeldaPlayMsuAudioTrack(s_gameTrackDuringMod);
    }

    // ZeldaPlayMsuAudioTrack: while a mod's music plays, the game's track requests wait for it to stop.
    private static bool ModMusicHoldsTrack(byte music_ctrl)
    {
        if (!s_modActive || s_replacing >= 0 || (music_ctrl & 0xf0) == 0xf0)
            return false;
        s_gameTrackDuringMod = music_ctrl;
        return true;
    }

    /// <summary>
    /// A mod replaces one of the game's music tracks (1-0x3F, music_control's values): each time the game plays it,
    /// the file plays instead (from the start; the game's other tracks play as usual). False: no such file / format.
    /// </summary>
    public static bool ReplaceMusic(int track, string path, double? loopSeconds)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (track is < 1 or > 0xef || !File.Exists(path) || ext is not (".ogg" or ".mp3" or ".wav" or ".pcm"))
            return false;
        ZeldaApuLock();
        s_musicReplaced[track] = (path, loopSeconds);
        ZeldaApuUnlock();
        return true;
    }

    /// <summary>The game's own track again (playing now: the game's comes back).</summary>
    public static void RestoreMusic(int track)
    {
        ZeldaApuLock();
        bool now = s_musicReplaced.Remove(track) && s_replacing == track;
        ZeldaApuUnlock();
        if (now)
        {
            StopReplacedMusic();
            ZeldaPlayMsuAudioTrack((byte)track);
        }
    }

    private static void StopReplacedMusic()
    {
        ZeldaApuLock();
        s_modActive = false;
        s_modPlaying = null;
        s_replacing = -1;
        ZeldaApuUnlock();
    }

    // ZeldaRestoreMusicAfterLoad_Locked: a save state brings back the sound chip's state, not a track request.
    private static void ReplacedTrackAfterLoad()
    {
        PackTrackAfterLoad();   // a mod's music pack, too
        if (s_musicReplaced.Count == 0 && s_replacing < 0)
            return;
        if (s_musicReplaced.ContainsKey(Ram.music_unk1))
        {
            s_replacing = -1;   // start it again
            ReplacedTrack(Ram.music_unk1);
        }
        else if (s_replacing >= 0)
            StopReplacedMusic();
    }

    // ZeldaPlayMsuAudioTrack: a track a mod replaced plays its file; another track of the game (or the fade out,
    // 0xF1) stops it. True: the request was handled here.
    private static bool ReplacedTrack(byte music_ctrl)
    {
        if (s_musicReplaced.Count == 0 && s_replacing < 0)
            return false;
        if ((music_ctrl & 0xf0) == 0xf0)
        {
            if (s_replacing >= 0 && music_ctrl == 0xf1)
                StopReplacedMusic();
            return s_replacing >= 0;   // the volume changes of a replaced track are not the game's music's
        }
        if (s_musicReplaced.TryGetValue(music_ctrl, out var r))
        {
            if (s_replacing == music_ctrl && s_modActive)
                return true;   // already playing it
            if (s_modActive && s_replacing < 0)
                return false;  // a mod's own music holds the game's requests (ModMusicHoldsTrack)
            PlayModMusic(r.path, r.loop);
            s_modVolume = s_musicVolumes.GetValueOrDefault(music_ctrl, 1f);   // the game data's own volume of it
            s_replacing = music_ctrl;
            return true;
        }
        if (s_replacing >= 0)
            StopReplacedMusic();   // the game's own track: below
        return false;
    }

    // ZeldaRenderAudio (audio lock held): mixed over the (paused) game's music.
    private static void ModMusicMix(short[] audio_buffer, int samples, int channels)
    {
        var task = s_modPlaying;
        if (!s_modActive || task == null || !task.IsCompletedSuccessfully || channels != 2)
            return;
        var t = task.Result;
        int frames = t.Samples.Length / 2;
        if (frames == 0)
            return;
        int loop = s_modLoopOverride == -2 ? t.LoopFrame : s_modLoopOverride;
        float vol = Config.Instance.MsuVolume / 100f * s_modVolume;
        for (int i = 0; i < samples; i++)
        {
            if (s_modPos >= frames)
            {
                if (loop < 0 || loop >= frames) { s_modActive = false; return; }
                s_modPos = loop;
            }
            int o = i * 2, p = s_modPos * 2;
            audio_buffer[o] = Clip(audio_buffer[o] + t.Samples[p] * vol);
            audio_buffer[o + 1] = Clip(audio_buffer[o + 1] + t.Samples[p + 1] * vol);
            s_modPos++;
        }
    }

    private static short Clip(float v) => (short)Math.Clamp((int)v, short.MinValue, short.MaxValue);

    // ---- Decoding: any of the formats to interleaved stereo floats, then to the output rate ----

    /// <summary>A music or sound file as the game plays it: interleaved stereo at <paramref name="rate"/> (the editor's Listen); null: unknown.</summary>
    internal static short[] DecodeFile(string path, int rate)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (!File.Exists(path) || ext is not (".ogg" or ".mp3" or ".wav" or ".pcm")) return null;
        try { return DecodeModTrack(path, ext, rate).Samples; } catch { return null; }
    }

    private static ModTrack DecodeModTrack(string path, string ext, int rate)
    {
        try
        {
            float[] data; int channels, srcRate, loop = 0;
            switch (ext)
            {
                case ".ogg":
                {
                    using var r = new NVorbis.VorbisReader(path);
                    channels = r.Channels; srcRate = r.SampleRate;
                    data = ReadAll(buf => r.ReadSamples(buf, 0, buf.Length));
                    break;
                }
                case ".mp3":
                {
                    using var r = new NLayer.MpegFile(path);
                    channels = r.Channels; srcRate = r.SampleRate;
                    data = ReadAll(buf => r.ReadSamples(buf, 0, buf.Length));
                    break;
                }
                case ".wav":
                    (data, channels, srcRate) = ReadWav(path);
                    break;
                default:   // MSU-1 .pcm: "MSU1", loop frame, 44.1 kHz 16-bit stereo
                {
                    byte[] b = File.ReadAllBytes(path);
                    if (b.Length < 8 || BitConverter.ToUInt32(b, 0) != 0x3155534d)
                        throw new InvalidDataException("not an MSU-1 file");
                    loop = (int)BitConverter.ToUInt32(b, 4);
                    channels = 2; srcRate = 44100;
                    data = new float[(b.Length - 8) / 2];
                    for (int i = 0; i < data.Length; i++)
                        data[i] = BitConverter.ToInt16(b, 8 + i * 2) / 32768f;
                    break;
                }
            }
            return new ModTrack { Samples = ToOutput(data, channels, srcRate, rate), LoopFrame = (int)((long)loop * rate / srcRate) };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Cannot read music {path}: {ex.Message}");
            return new ModTrack { Samples = Array.Empty<short>(), LoopFrame = -1 };
        }
    }

    private static float[] ReadAll(Func<float[], int> read)
    {
        var all = new List<float>();
        var buf = new float[16384];
        int n;
        while ((n = read(buf)) > 0)
            all.AddRange(new ArraySegment<float>(buf, 0, n));
        return all.ToArray();
    }

    // PCM (8, 16, 24, 32-bit) or float (32-bit) WAV.
    private static (float[], int, int) ReadWav(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        if (new string(r.ReadChars(4)) != "RIFF") throw new InvalidDataException("not a WAV file");
        r.ReadInt32();
        if (new string(r.ReadChars(4)) != "WAVE") throw new InvalidDataException("not a WAV file");
        int format = 1, channels = 2, rate = 44100, bits = 16;
        while (r.BaseStream.Position + 8 <= r.BaseStream.Length)
        {
            string id = new string(r.ReadChars(4));
            int size = r.ReadInt32();
            if (id == "fmt ")
            {
                format = r.ReadInt16(); channels = r.ReadInt16(); rate = r.ReadInt32();
                r.ReadInt32(); r.ReadInt16(); bits = r.ReadInt16();
                if (format == 0xfffe && size >= 26) { r.ReadBytes(8); format = r.ReadInt16(); r.ReadBytes(size - 26); }
                else r.ReadBytes(size - 16);
            }
            else if (id == "data")
            {
                int n = size / (bits / 8);
                var d = new float[n];
                for (int i = 0; i < n; i++)
                    d[i] = format == 3 ? r.ReadSingle()
                         : bits == 8 ? (r.ReadByte() - 128) / 128f
                         : bits == 16 ? r.ReadInt16() / 32768f
                         : bits == 24 ? (r.ReadByte() | r.ReadByte() << 8 | (sbyte)r.ReadByte() << 16) / 8388608f
                         : r.ReadInt32() / 2147483648f;
                return (d, channels, rate);
            }
            else
                r.ReadBytes(size + (size & 1));
        }
        throw new InvalidDataException("WAV without data");
    }

    // Any channel count to stereo, any rate to the output's (linear interpolation).
    private static short[] ToOutput(float[] data, int channels, int srcRate, int rate)
    {
        int srcFrames = data.Length / Math.Max(1, channels);
        long frames = (long)srcFrames * rate / srcRate;
        var o = new short[frames * 2];
        for (long f = 0; f < frames; f++)
        {
            double pos = (double)f * srcRate / rate;
            int i0 = (int)pos, i1 = Math.Min(i0 + 1, srcFrames - 1);
            float t = (float)(pos - i0);
            for (int c = 0; c < 2; c++)
            {
                int ch = channels == 1 ? 0 : Math.Min(c, channels - 1);
                float v = data[i0 * channels + ch] * (1 - t) + data[i1 * channels + ch] * t;
                o[f * 2 + c] = (short)Math.Clamp((int)(v * 32767), short.MinValue, short.MaxValue);
            }
        }
        return o;
    }
}
