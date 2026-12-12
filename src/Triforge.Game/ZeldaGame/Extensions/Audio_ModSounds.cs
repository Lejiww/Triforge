using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): sound effects a mod brings (.ogg, .mp3, .wav, decoded once like its music). A mod may replace one
/// of the game's sound effects (the sound_effect_1 / sound_effect_2 values the NMI sends to the sound chip): that
/// value is not sent, the file plays instead, panned as the game asked (bits 6-7: 0x40 left, 0x80 right). It may also
/// play a file at will. Any number at once, mixed over the game's sound. Nothing here runs unless a mod uses it.
/// </summary>
public static partial class Audio
{
    // (channel 1 / 2, effect id 1-0x3F) -> file
    private static readonly Dictionary<(int, int), string> s_effectReplaced = new();
    // key: the effect a replacement plays for (source * 256 + id, AudioBus), -1 none; bus / send: played through that
    // bus at that level (-1: none).
    private static readonly List<(Task<ModTrack> track, int pos, float left, float right, int key, int bus, float send)> s_voices = new();

    /// <summary>Mods' sound effects playing now.</summary>
    public static int ModEffectsPlaying => s_voices.Count;

    /// <summary>
    /// A mod replaces one of the game's sound effects: channel 1 (sound_effect_1) or 2 (sound_effect_2), the effect
    /// 1-0x3F (without the pan bits). False: no such file / format.
    /// </summary>
    public static bool ReplaceEffect(int channel, int effect, string path)
    {
        if (channel is not (1 or 2) || effect is < 1 or > 0x3f || !Decodable(path))
            return false;
        ZeldaApuLock();
        s_effectReplaced[(channel, effect)] = path;
        ZeldaApuUnlock();
        Load(path);   // decoded ahead, so the first one plays on time
        return true;
    }

    /// <summary>The game's own sound effect again.</summary>
    public static void RestoreEffect(int channel, int effect)
    {
        ZeldaApuLock();
        s_effectReplaced.Remove((channel, effect));
        ZeldaApuUnlock();
    }

    /// <summary>
    /// Plays a mod's sound file once; pan -1 (left) to 1 (right); also sent to sound bus <paramref name="bus"/>
    /// (AudioBus, -1: none) at level <paramref name="send"/>. False: no such file / format.
    /// </summary>
    public static bool PlayEffect(string path, float pan = 0, int bus = -1, float send = 0, float volume = 1)
    {
        if (!Decodable(path))
            return false;
        var track = Load(path);
        ZeldaApuLock();
        volume = Math.Clamp(volume, 0, 1);
        float l = Math.Clamp(1 - pan, 0, 1) * volume, r = Math.Clamp(1 + pan, 0, 1) * volume;
        if (s_voices.Count < 32)
            s_voices.Add((track, 0, l, r, -1, bus, Math.Max(0, send)));
        ZeldaApuUnlock();
        return true;
    }

    private static bool Decodable(string path) =>
        File.Exists(path) && Path.GetExtension(path).ToLowerInvariant() is ".ogg" or ".mp3" or ".wav";

    private static Task<ModTrack> Load(string path)
    {
        int rate = Math.Clamp((int)Config.Instance.AudioFreq, 11025, 48000);
        string ext = Path.GetExtension(path).ToLowerInvariant();
        ZeldaApuLock();
        try
        {
            if (!s_modTracks.TryGetValue(path, out var task))
                s_modTracks[path] = task = Task.Run(() => DecodeModTrack(path, ext, rate));
            return task;
        }
        finally { ZeldaApuUnlock(); }
    }

    // zelda_apu_write of port 2 / 3 (sound_effect_1 / _2): a replaced effect plays the mod's file; 0 goes to the chip.
    private static byte ReplacedEffect(int port, byte val)
    {
        if (val == 0 || s_effectReplaced.Count == 0 ||
            !s_effectReplaced.TryGetValue((port - 1, val & 0x3f), out var path))
            return val;
        float pan = (val & 0xc0) switch { 0x40 => -0.7f, 0x80 => 0.7f, _ => 0 };
        float gain = s_effectVolumes.GetValueOrDefault((port - 1, val & 0x3f), 1f);   // the game data's own volume of it
        var track = Load(path);
        ZeldaApuLock();   // the game's frame writes the ports without it; the mixing thread reads the voices
        if (s_voices.Count < 32)   // a bus hears it as the effect it replaces
            s_voices.Add((track, 0, Math.Clamp(1 - pan, 0, 1) * gain, Math.Clamp(1 + pan, 0, 1) * gain, (port - 1) * 256 + (val & 0x3f), -1, 0));
        ZeldaApuUnlock();
        return 0;
    }

    private static bool s_pausedEffect;

    /// <summary>
    /// A screen that keeps the sound pauses the game (a mod's menu): the sound effects asked meanwhile (Game.Sound.Play,
    /// sound_effect_1 / _2) go to the sound chip as the NMI sends them (the value, then 0 the next time), the game's
    /// frames not running. Audio lock held.
    /// </summary>
    public static void PausedEffects()
    {
        byte a = Ram.sound_effect_1, b = Ram.sound_effect_2;
        if (a == 0 && b == 0 && !s_pausedEffect)
            return;
        ApuWrite(2, a);
        ApuWrite(3, b);
        Ram.sound_effect_1 = 0;
        Ram.sound_effect_2 = 0;
        ZeldaPushApuState();
        s_pausedEffect = a != 0 || b != 0;
    }

    // ZeldaRenderAudio (audio lock held): the playing effects mixed in.
    private static void EffectsMix(short[] audio_buffer, int samples, int channels)
    {
        if (channels != 2)
            return;
        float vol = Config.Instance.MsuVolume / 100f;
        for (int v = s_voices.Count - 1; v >= 0; v--)
        {
            var (task, pos, l, r, key, bus, send) = s_voices[v];
            if (!task.IsCompleted)
                continue;   // still decoding: starts when ready
            var t = task.IsCompletedSuccessfully ? task.Result : null;
            int frames = t?.Samples.Length / 2 ?? 0;
            int n = Math.Min(samples, frames - pos);
            for (int i = 0; i < n; i++)
            {
                int o = i * 2, p = (pos + i) * 2;
                audio_buffer[o] = Clip(audio_buffer[o] + t.Samples[p] * vol * l);
                audio_buffer[o + 1] = Clip(audio_buffer[o + 1] + t.Samples[p + 1] * vol * r);
            }
            if (AudioBus.Live != 0 && n > 0)
                foreach (var b in AudioBus.Buses)   // port (modding): the sound buses hearing it
                {
                    float g = AudioBus.SendOf(b, key, bus, send) * vol / 32768f;
                    if (g == 0 || b.Frames != samples)
                        continue;
                    for (int i = 0; i < n; i++)
                    {
                        int o = i * 2, p = (pos + i) * 2;
                        b.Input[o] += t.Samples[p] * g * l;
                        b.Input[o + 1] += t.Samples[p + 1] * g * r;
                    }
                }
            if (n <= 0 || pos + n >= frames)
                s_voices.RemoveAt(v);
            else
                s_voices[v] = (task, pos + n, l, r, key, bus, send);
        }
    }
}
