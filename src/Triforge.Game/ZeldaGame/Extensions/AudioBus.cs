using System;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): auxiliary sound buses (a mod's reverb, echo, filter...). A bus receives chosen parts of the game's
/// sound before the mix, each with a send level: the sound effects (by channel and id, or all of them), the ambient
/// loops, the music (the sound chip's music voices and the music files), the mods' sound files. The voices are taken
/// from the sound chip as they go into the mix (their volume and pan; an effect made of several voices - its parts
/// chained by the sound driver - counts as the effect asked), so the original synthesis and the dry mix stay as they
/// are. Each render, every bus that processes (a mod gave it a processor, through <see cref="GameHost.Sound"/>) gets
/// its block (stereo floats at the output rate) and gives back its wet sound, mixed in with the same block: in step
/// with the game's. Nothing here runs while no bus processes.
/// </summary>
public static class AudioBus
{
    public const int Max = Dsp.BusSlots;
    /// <summary>The sources of the sound driver's effects: the ambient loops (sound_effect_ambient), sound_effect_1, sound_effect_2.</summary>
    public const int Ambient = 0, Channel1 = 1, Channel2 = 2;

    public sealed class Bus
    {
        public readonly int Index;
        internal Bus(int index) { Index = index; Array.Fill(EffectLevel, float.NaN); }

        /// <summary>Taken by a mod (Game.Sound.CreateBus).</summary>
        public bool Open;
        /// <summary>A processor is set: the bus captures, and its <see cref="Output"/> is mixed in.</summary>
        public bool Processing;

        /// <summary>The music's send level: the sound chip's music voices, the music files (MSU-1, packs, a mod's).</summary>
        public float Music;
        /// <summary>The send level of every sound effect (sound_effect_1 / _2) with no level of its own.</summary>
        public float Effects;
        /// <summary>The send level of every ambient loop with no level of its own.</summary>
        public float Ambients;
        /// <summary>A sound's own send level ([source * 256 + id]; NaN: the default of its source).</summary>
        public readonly float[] EffectLevel = new float[3 * 256];
        /// <summary>The wet sound's level into the mix.</summary>
        public float Return = 1;

        /// <summary>This render's bus: stereo interleaved, -1..1, <see cref="Frames"/> frames.</summary>
        public float[] Input = new float[0];
        /// <summary>The processor's wet sound for this render (cleared before it runs).</summary>
        public float[] Output = new float[0];
        public int Frames;
        /// <summary>The loudest sample of the last render's input.</summary>
        public float Peak;

        // The level each source's sound gets this render (resolved: its own, its effect's, the default).
        internal readonly float[] Resolved = new float[3 * 256];

        /// <summary>Everything back to nothing sent, the return at 1, no processor.</summary>
        public void Reset()
        {
            Processing = false;
            Music = Effects = Ambients = 0;
            Array.Fill(EffectLevel, float.NaN);
            Return = 1;
            Peak = 0;
        }
    }

    public static readonly Bus[] Buses = { new(0), new(1), new(2), new(3) };

    /// <summary>Buses processing (0: the sound is rendered exactly as without buses).</summary>
    public static int Live { get; private set; }
    /// <summary>The sound card's output rate (the options' sound quality).</summary>
    public static int SampleRate => Math.Max(8000, (int)Config.Instance.AudioFreq);

    /// <summary>
    /// The rate of a render of <paramref name="samples"/> frames: the sound card's when it is its block, else a game
    /// frame's worth a 60th of a second (the video recorder's).
    /// </summary>
    public static int RateOf(int samples) => samples == 534 * SampleRate / 32000 ? SampleRate : samples * 60;

    /// <summary>After a bus opened, closed, or got or lost its processor (audio lock held).</summary>
    public static void Changed()
    {
        int n = 0;
        foreach (var b in Buses)
            if (b.Open && b.Processing)
                n++;
        Live = n;
    }

    // Which effect each chained part belongs to ([source * 256 + part] = the effect asked; 0: none), from the sound
    // driver's own tables (the next part of each effect).
    private static readonly byte[] s_origin = new byte[3 * 256];
    private static readonly int[] kChainTable = { 0x1800, 0x189e, 0x199a };
    private static short[] s_music = new short[0];

    /// <summary>Before the sound chip's frame (audio lock held): the buses' send levels.</summary>
    internal static void BeforeRender(SpcPlayer player)
    {
        player.Dsp.BusCount = Live;
        if (Live == 0)
            return;
        Array.Clear(s_origin);
        for (int s = 0; s < 3; s++)
            for (int id = 1; id < 256; id++)
            {
                int next = player.Ram[kChainTable[s] + id - 1];
                // the ambient loops have one part more at most (Port1_Play_Inner), the effects a chain (Port2/3_HandleCmd)
                for (int k = 0; k < (s == Ambient ? 1 : 8) && next != 0 && next != id; k++)
                {
                    if (s_origin[s * 256 + next] == 0)
                        s_origin[s * 256 + next] = (byte)id;
                    next = player.Ram[kChainTable[s] + next - 1];
                }
            }
        foreach (var b in Buses)
        {
            if (!(b.Open && b.Processing))
                continue;
            for (int s = 0; s < 3; s++)
                for (int id = 0; id < 256; id++)
                {
                    int k = s * 256 + id;
                    float v = b.EffectLevel[k];
                    if (float.IsNaN(v) && s_origin[k] != 0)
                        v = b.EffectLevel[s * 256 + s_origin[k]];
                    b.Resolved[k] = float.IsNaN(v) ? (s == Ambient ? b.Ambients : b.Effects) : v;
                }
        }
    }

    /// <summary>
    /// Each voice's send level to each bus (SpcPlayer_GenerateSamples, as the voices change hands): an effect's voice
    /// by its effect, the other voices taken by effects by the bus's default, the rest the music's.
    /// </summary>
    internal static void VoiceSends(SpcPlayer player)
    {
        var dsp = player.Dsp;
        if (dsp.BusCount == 0)
            return;
        for (int v = 0; v < 8; v++)
        {
            int bit = 1 << v;
            int source = (player.Port1Active & bit) != 0 ? Ambient : (player.Port2Active & bit) != 0 ? Channel1 :
                (player.Port3Active & bit) != 0 ? Channel2 : -1;
            int key = source * 256 + player.Channels[v].SfxWhichSound;
            bool effect = (player.IsChanOn & bit) != 0;
            foreach (var b in Buses)
                dsp.BusSend[b.Index * 8 + v] = !(b.Open && b.Processing) ? 0 :
                    source >= 0 ? b.Resolved[key] : effect ? b.Effects : b.Music;
        }
    }

    /// <summary>The sound chip's part of each bus for this render (after its frame).</summary>
    internal static void FromChip(Dsp dsp, int samples)
    {
        foreach (var b in Buses)
        {
            if (!(b.Open && b.Processing))
                continue;
            if (b.Input.Length < samples * 2)
            {
                b.Input = new float[samples * 2];
                b.Output = new float[samples * 2];
            }
            b.Frames = samples;
            dsp.GetBusSamples(b.Index, b.Input, samples);
        }
    }

    /// <summary>True when the music files go to a bus this render: they are mixed apart first (<see cref="MusicBuffer"/>).</summary>
    internal static bool MusicSent()
    {
        foreach (var b in Buses)
            if (b.Open && b.Processing && b.Music != 0)
                return true;
        return false;
    }

    /// <summary>A cleared buffer the music files are mixed into, before <see cref="AddMusic"/>.</summary>
    internal static short[] MusicBuffer(int samples, int channels)
    {
        if (s_music.Length < samples * channels)
            s_music = new short[samples * channels];
        Array.Clear(s_music, 0, samples * channels);
        return s_music;
    }

    /// <summary>The music files into the mix and into each bus at its music level.</summary>
    internal static void AddMusic(short[] audio, short[] music, int samples, int channels)
    {
        for (int i = 0; i < samples * channels; i++)
            audio[i] = (short)Math.Clamp(audio[i] + music[i], short.MinValue, short.MaxValue);
        if (channels != 2)
            return;
        foreach (var b in Buses)
        {
            if (!(b.Open && b.Processing) || b.Music == 0)
                continue;
            float g = b.Music / 32768f;
            for (int i = 0; i < samples * 2; i++)
                b.Input[i] += music[i] * g;
        }
    }

    /// <summary>The level a bus gives a replaced effect (its source and id) or a file played through it.</summary>
    internal static float SendOf(Bus b, int key, int bus, float send) =>
        !(b.Open && b.Processing) ? 0 : bus == b.Index ? send : key >= 0 ? b.Resolved[key] : 0;

    /// <summary>Every bus's wet sound into the mix (after the processors ran).</summary>
    internal static void MixReturns(short[] audio, int samples, int channels)
    {
        foreach (var b in Buses)
        {
            if (!(b.Open && b.Processing) || b.Frames != samples)
                continue;
            float peak = 0;
            for (int i = 0; i < samples * 2; i++)
                peak = Math.Max(peak, Math.Abs(b.Input[i]));
            b.Peak = peak;
            if (b.Return == 0)
                continue;
            float g = b.Return * 32768f;
            if (channels == 2)
                for (int i = 0; i < samples * 2; i++)
                    audio[i] = Clip(audio[i] + b.Output[i] * g);
            else
                for (int i = 0; i < samples; i++)
                    audio[i] = Clip(audio[i] + (b.Output[i * 2] + b.Output[i * 2 + 1]) * 0.5f * g);
        }
    }

    private static short Clip(float v) => float.IsNaN(v) ? (short)0 : (short)Math.Clamp((int)v, short.MinValue, short.MaxValue);
}
