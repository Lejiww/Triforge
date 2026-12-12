using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): a mod's sounds that play on until stopped (crickets in the night, a stream, birds singing), each with
/// a volume and a pan it may change at any time; the change is smoothed over a few hundredths of a second so nothing
/// clicks. Mixed with the mods' sound effects, over the game's sound. Nothing here runs unless a mod uses it.
/// </summary>
public static partial class Audio
{
    /// <summary>One of a mod's looping sounds (the API's SoundLoop holds it).</summary>
    public sealed class ModLoop
    {
        internal Task Track;   // a Task<ModTrack>
        internal int Pos;
        internal float Volume, Pan, NowVolume, NowPan, FadeStep;
        internal bool Stopping, Done, Once;

        /// <summary>Its volume, 0 .. 1 (reached smoothly).</summary>
        public float TargetVolume { get => Volume; set => Volume = Math.Clamp(value, 0f, 1f); }
        /// <summary>Its pan, -1 left .. 1 right (reached smoothly).</summary>
        public float TargetPan { get => Pan; set => Pan = Math.Clamp(value, -1f, 1f); }
        /// <summary>It still plays (or still fades out).</summary>
        public bool Playing => !Done;

        /// <summary>Fades out over <paramref name="seconds"/>, then stops.</summary>
        public void Stop(double seconds)
        {
            ZeldaApuLock();
            Stopping = true;
            FadeStep = (float)(1.0 / Math.Max(1, seconds * 48000));
            ZeldaApuUnlock();
        }
    }

    private static readonly List<ModLoop> s_loops = new();

    /// <summary>A mod's sound file playing on in a loop (<paramref name="once"/>: to its end only); null: no such file / format.</summary>
    public static ModLoop PlayLoop(string path, float volume, float pan, bool once = false)
    {
        if (!Decodable(path))
            return null;
        var loop = new ModLoop { Track = Load(path), Volume = Math.Clamp(volume, 0f, 1f), Pan = Math.Clamp(pan, -1f, 1f), Once = once };
        loop.NowVolume = 0;
        loop.NowPan = loop.Pan;
        ZeldaApuLock();
        if (s_loops.Count < 24)
            s_loops.Add(loop);
        else
            loop.Done = true;
        ZeldaApuUnlock();
        return loop;
    }

    // ZeldaRenderAudio (audio lock held): the loops mixed in.
    private static void LoopsMix(short[] audio_buffer, int samples, int channels)
    {
        if (channels != 2)
            return;
        float vol = Config.Instance.MsuVolume / 100f;
        for (int v = s_loops.Count - 1; v >= 0; v--)
        {
            var lp = s_loops[v];
            if (!lp.Track.IsCompleted)
                continue;
            var t = lp.Track.IsCompletedSuccessfully ? ((Task<ModTrack>)lp.Track).Result : null;
            int frames = t?.Samples.Length / 2 ?? 0;
            if (frames == 0)
            {
                lp.Done = true;
                s_loops.RemoveAt(v);
                continue;
            }
            for (int i = 0; i < samples; i++)
            {
                // towards the volume and pan asked, about 50 ms to get there
                float target = lp.Stopping ? 0 : lp.Volume;
                lp.NowVolume += (target - lp.NowVolume) * 0.0005f;
                lp.NowPan += (lp.Pan - lp.NowPan) * 0.0005f;
                if (lp.Stopping)
                {
                    lp.NowVolume = Math.Max(0, lp.NowVolume - lp.FadeStep);
                    if (lp.NowVolume <= 0) { lp.Done = true; break; }
                }
                if (lp.Pos >= frames)
                {
                    if (lp.Once) { lp.Done = true; break; }
                    lp.Pos = 0;
                }
                float g = lp.NowVolume * vol, l = g * Math.Clamp(1 - lp.NowPan, 0, 1), r = g * Math.Clamp(1 + lp.NowPan, 0, 1);
                int o = i * 2, p = lp.Pos * 2;
                audio_buffer[o] = Clip(audio_buffer[o] + t.Samples[p] * l);
                audio_buffer[o + 1] = Clip(audio_buffer[o + 1] + t.Samples[p + 1] * r);
                lp.Pos++;
            }
            if (lp.Done)
                s_loops.RemoveAt(v);
        }
    }

    /// <summary>Every loop stopped at once (the game closing, a reset of the mods' sounds).</summary>
    public static void StopLoops()
    {
        ZeldaApuLock();
        foreach (var lp in s_loops) lp.Done = true;
        s_loops.Clear();
        ZeldaApuUnlock();
    }
}
